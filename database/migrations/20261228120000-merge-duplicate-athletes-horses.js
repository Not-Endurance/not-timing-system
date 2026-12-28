// Before athletes and horses had shared collections, each event created its own. The same athlete or horse is therefore stored
// many times, with a different id each time. This merges the records whose names match into one, and points every
// participation and combination that used the others at it.
//
// Names match when they differ only in case and spaces. An event held with English names can store only the English name, so
// a copy without a record also matches the one record that has its name as the English name.
//
// A matching name can still be a different athlete or horse, so records are kept apart when:
//
// - they have different FEI ids, countries or users, or
// - they are in the setup of the same event under different numbers. The app refuses to load a setup that has the same
//   athlete or horse in two combinations. Two horses in one event are different horses even without a setup, but an athlete
//   can ride more than one.
//
// If any records in a group of matching names have to be kept apart, only those that share an FEI id are merged. The rest of
// the group is left as it is, because the name alone doesn't say which of them each record belongs to.
//
// Old events stored the id 0 for every athlete, so an id without a record is not enough to tell who it is. Its copies are
// matched by id and name together.
//
// Only the id changes in events. The name, club and FEI id that an event was held with stay as they were.
//
// Three groups can't be told apart by these rules. The organiser decided them by hand, and CORRECTIONS fixes their data first,
// so that the rules then merge them. A database without these records is not affected.
//
// It also stamps DomainVersion on the country inside each stored athlete. The earlier migrations left out that collection, so
// the app refused to load those athletes: "Country: stored 0, code 1".
//
// It stops if any event is live. Set MIGRATION_DRY_RUN=1 to list every group without writing anything. Names are only
// printed in a dry run, because the logs of a real run can be public.

const DRY_RUN = process.env.MIGRATION_DRY_RUN === "1";

const EVENTS = "event_informations";
const PARTICIPATIONS = "event_participations";
const CONFIGURE_EVENTS = "configure_events";

const COUNTRY_VERSION = 1;
const UNSTAMPED = { "Country._id": { $exists: true }, "Country.DomainVersion": { $in: [null, 0] } };

const KINDS = [
  {
    collection: "athletes",
    field: "Athlete",
    canStartTwice: true,
    filled: ["NameEnglish", "FeiId", "Club", "User"],
    isFeiId: (value) => /^\d+$/.test(value) && Number(value) <= 2147483647,
  },
  {
    collection: "horses",
    field: "Horse",
    canStartTwice: false,
    filled: ["NameEnglish", "FeiId"],
    isFeiId: () => true,
  },
];

const CORRECTIONS = {
  // A test event that was never started. It has the same athlete twice, which would keep that athlete's records apart.
  testEvent: { _id: 428335793, Name: "Тест" },
  // The copies of the first athlete have a mistyped FEI id. The second is the same athlete, with the right one.
  feiId: { copies: 1444824594, record: 1017609938 },
  // This athlete is stored with the wrong country.
  country: { record: 110426193, isoCode: "ROU" },
};

function isBlank(value) {
  return value === undefined || value === null || (typeof value === "string" && value.trim() === "");
}

function nameKey(name) {
  return isBlank(name) ? null : name.normalize("NFC").trim().replace(/\s+/g, " ").toLowerCase();
}

// Every combination stored in a participation or in the setup of an event, with its path in that document.
function combinationsOf(collection, document) {
  if (collection === PARTICIPATIONS) {
    return document.Combination ? [{ path: "Combination", combination: document.Combination }] : [];
  }
  const listed = (document.Combinations ?? []).map((combination, i) => ({ path: `Combinations.${i}`, combination }));
  const competing = (document.Competitions ?? []).flatMap((competition, i) =>
    (competition.Participations ?? []).map((participation, j) => ({
      path: `Competitions.${i}.Participations.${j}.Combination`,
      combination: participation.Combination,
    }))
  );
  return [...listed, ...competing].filter(({ combination }) => combination);
}

// Corrects the loaded documents. Returns the test event's id if it has to be deleted, and the values to write.
async function correct(db, documents, athletes) {
  const { testEvent, feiId, country } = CORRECTIONS;
  const changes = [];
  const change = (collection, id, set) => changes.push({ collection, id, set });

  const isTestEvent = ({ collection, document }) =>
    collection === CONFIGURE_EVENTS && document._id === testEvent._id && document.Name === testEvent.Name;
  const isUsed =
    (await db.collection(EVENTS).countDocuments({ _id: testEvent._id })) > 0 ||
    documents.some(({ collection, document }) => collection === PARTICIPATIONS && document.EventId === testEvent._id);
  const deletedEvent = !isUsed && documents.some(isTestEvent) ? testEvent._id : null;
  const kept = deletedEvent === null ? documents : documents.filter((x) => !isTestEvent(x));

  const right = athletes.find(({ _id }) => _id === feiId.record);
  const wrong = athletes.find(({ _id }) => _id === country.record);
  const stored = await db.collection("countries").findOne({ IsoCode: country.isoCode });
  if (wrong && stored && wrong.Country?._id !== stored._id) {
    wrong.Country = stored;
    change("athletes", wrong._id, { Country: stored });
  }
  for (const { collection, document } of kept) {
    for (const { path, combination } of combinationsOf(collection, document)) {
      const copy = combination.Athlete;
      if (copy?._id === feiId.copies && !isBlank(right?.FeiId) && copy.FeiId !== right.FeiId) {
        copy.FeiId = right.FeiId;
        change(collection, document._id, { [`${path}.Athlete.FeiId`]: right.FeiId });
      }
      if (copy?._id === country.record && stored && copy.Country?._id !== stored._id) {
        copy.Country = stored;
        change(collection, document._id, { [`${path}.Athlete.Country`]: stored });
      }
    }
  }
  return { documents: kept, deletedEvent, changes };
}

// One entry per stored record, with every copy of it in an event, and one per id and name for the copies without a record.
function collect(records, documents, field) {
  const entries = new Map(records.map((record) => [String(record._id), { id: record._id, record, uses: [] }]));
  for (const { collection, document } of documents) {
    const eventId = collection === PARTICIPATIONS ? document.EventId : document._id;
    for (const { path, combination } of combinationsOf(collection, document)) {
      const copy = combination[field];
      if (isBlank(copy?._id)) {
        continue;
      }
      const recordKey = String(copy._id);
      const key = entries.has(recordKey) ? recordKey : `${copy._id} ${nameKey(copy.Name)}`;
      if (!entries.has(key)) {
        entries.set(key, { id: copy._id, record: null, uses: [] });
      }
      entries.get(key).uses.push({ collection, document, path, eventId, number: combination.Number, copy });
    }
  }
  return [...entries.values()];
}

// The values an entry has for a field: its record's, or those of its copies when the record has none.
function valuesOf(entry, read) {
  const stored = entry.record && read(entry.record);
  const values = isBlank(stored) ? entry.uses.map(({ copy }) => read(copy)) : [stored];
  return values.filter((value) => !isBlank(value)).map((value) => String(value).trim());
}

const feiIds = (entry) => valuesOf(entry, (x) => x.FeiId);

// Old copies have a country id of 0 or one that no longer exists, and some have the NF code in place of the ISO code. The
// code is looked up in the countries collection, so the same country always gives the same value.
function countryReader(countries) {
  const byCode = new Map();
  for (const country of countries) {
    for (const code of [country.NfCode, country.IsoCode].filter((x) => !isBlank(x))) {
      byCode.set(code.toUpperCase(), country._id);
    }
  }
  return ({ Country: country }) =>
    byCode.get(country?.IsoCode?.toUpperCase()) ?? country?.IsoCode ?? nameKey(country?.Name);
}

function reasonsToKeepApart(entries, readCountry, canStartTwice) {
  const differ = (read) => new Set(entries.flatMap((entry) => valuesOf(entry, read))).size > 1;
  const reasons = [];
  if (differ((x) => x.FeiId)) {
    reasons.push("different FEI ids");
  }
  if (differ(readCountry)) {
    reasons.push("different countries");
  }
  if (differ((x) => x.User?._id)) {
    reasons.push("different users");
  }

  const starts = new Map();
  for (const entry of entries) {
    for (const { collection, eventId, number } of entry.uses) {
      if (canStartTwice && collection !== CONFIGURE_EVENTS) {
        continue;
      }
      starts.set(eventId, [...(starts.get(eventId) ?? []), { id: entry.id, number }]);
    }
  }
  const shared = [...starts].filter(([, uses]) =>
    uses.some((left) => uses.some((right) => left.id !== right.id && left.number !== right.number))
  );
  if (shared.length > 0) {
    reasons.push(`in the same event under different numbers (${shared.map(([eventId]) => eventId).join(", ")})`);
  }
  return reasons;
}

function groupBy(items, getKey) {
  const groups = new Map();
  for (const item of items) {
    const key = getKey(item);
    if (key !== null) {
      groups.set(key, [...(groups.get(key) ?? []), item]);
    }
  }
  return [...groups.values()];
}

// The function that gives the name an entry is matched by.
function keyReader(entries) {
  const records = entries.filter(({ record }) => record).map(({ record }) => record);
  const names = new Set(records.map((record) => nameKey(record.Name)));
  const byEnglishName = new Map();
  for (const record of records.filter(({ NameEnglish }) => !isBlank(NameEnglish))) {
    const english = nameKey(record.NameEnglish);
    byEnglishName.set(english, (byEnglishName.get(english) ?? new Set()).add(nameKey(record.Name)));
  }
  return ({ record, uses }) => {
    const key = nameKey((record ?? uses[0].copy).Name);
    const matches = byEnglishName.get(key);
    return !record && !names.has(key) && matches?.size === 1 ? [...matches][0] : key;
  };
}

// The one that stays: never id 0, then one that has a record, then one linked to a user, then one with an FEI id, then the one used most.
function chooseCanonical(entries) {
  const rank = (entry) => [
    entry.id === 0 ? 0 : 1,
    entry.record ? 1 : 0,
    entry.record?.User ? 1 : 0,
    isBlank(entry.record?.FeiId) ? 0 : 1,
    entry.uses.length,
    -entry.id,
  ];
  return entries.reduce((best, entry) => {
    const left = rank(entry);
    const right = rank(best);
    const at = left.findIndex((value, i) => value !== right[i]);
    return at !== -1 && left[at] > right[at] ? entry : best;
  });
}

function plan(entries, readCountry, canStartTwice) {
  const reasonsFor = (group) => reasonsToKeepApart(group, readCountry, canStartTwice);
  const merges = [];
  const apart = [];
  for (const group of groupBy(entries, keyReader(entries)).filter((x) => x.length > 1)) {
    const reasons = reasonsFor(group);
    if (reasons.length === 0) {
      merges.push(group);
      continue;
    }
    const sameFeiId = groupBy(group, (entry) => {
      const ids = new Set(feiIds(entry));
      return ids.size === 1 ? [...ids][0] : null;
    }).filter((x) => x.length > 1 && reasonsFor(x).length === 0);
    merges.push(...sameFeiId);
    apart.push({ group, reasons });
  }
  return {
    apart,
    merges: merges.map((group) => {
      const canonical = chooseCanonical(group);
      return { canonical, duplicates: group.filter((entry) => entry !== canonical) };
    }),
  };
}

// Values that only a duplicate has. The canonical record's own values are never replaced. An FEI id can also come from a copy
// in an event, because the whole group has at most one. The app only accepts a number for an athlete's.
function missingValues({ canonical, duplicates }, { filled, isFeiId }) {
  const found = {};
  for (const field of canonical.record ? filled : []) {
    const source = duplicates.find(({ record }) => record && !isBlank(record[field]));
    if (isBlank(canonical.record[field]) && source) {
      found[field] = source.record[field];
    }
  }
  if (canonical.record && isBlank(canonical.record.FeiId) && !found.FeiId) {
    const [feiId] = [canonical, ...duplicates].flatMap(feiIds);
    if (feiId && isFeiId(feiId)) {
      found.FeiId = feiId;
    }
  }
  return found;
}

function show(entry) {
  const source = entry.record ?? entry.uses[0].copy;
  const details = [
    feiIds(entry).length > 0 ? `FEI ${[...new Set(feiIds(entry))].join("/")}` : null,
    source.Club?.Name,
    entry.record ? null : "no record",
    `used ${entry.uses.length} times`,
  ].filter(Boolean);
  return `${entry.id} "${source.Name}" (${details.join(", ")})`;
}

async function ensureNoLiveEvent(db) {
  const live = await db.collection(EVENTS).findOne({ IsActive: true, EndDay: { $gt: new Date() } });
  if (live) {
    throw new Error(
      `Event ${live._id} is live. Deactivate it or wait until it ends, then run the migration again. Nothing was changed.`
    );
  }
}

module.exports = {
  async up(db) {
    await ensureNoLiveEvent(db);

    const loaded = [];
    for (const collection of [PARTICIPATIONS, CONFIGURE_EVENTS]) {
      for (const document of await db.collection(collection).find({}).toArray()) {
        loaded.push({ collection, document });
      }
    }

    const athletes = await db.collection("athletes").find({}).toArray();
    const { documents, deletedEvent, changes } = await correct(db, loaded, athletes);
    console.log(
      `corrections: ${changes.length} values changed, ${deletedEvent === null ? "no test event" : `test event ${deletedEvent}`} deleted`
    );

    const readCountry = countryReader(await db.collection("countries").find({}).toArray());
    const plans = [];
    for (const kind of KINDS) {
      const records =
        kind.collection === "athletes" ? athletes : await db.collection(kind.collection).find({}).toArray();
      const { merges, apart } = plan(
        collect(records, documents, kind.field),
        readCountry,
        kind.canStartTwice
      );
      plans.push({ kind, merges });

      const duplicates = merges.flatMap((merge) => merge.duplicates);
      const deleted = duplicates.filter(({ record }) => record).length;
      if (DRY_RUN) {
        for (const merge of merges) {
          const filled = Object.keys(missingValues(merge, kind));
          console.log(
            `merge ${kind.collection}: keep ${show(merge.canonical)}, replace ${merge.duplicates.map(show).join("; ")}` +
              (filled.length > 0 ? `; take ${filled.join(", ")} from the duplicates` : "")
          );
        }
        for (const { group, reasons } of apart) {
          console.log(`check ${kind.collection}: ${group.map(show).join("; ")}: ${reasons.join(", ")}`);
        }
      }
      console.log(
        `${DRY_RUN ? "Dry run, nothing written. " : ""}${kind.collection}: ${records.length} records, ` +
          `${merges.length} merged groups, ${deleted} duplicate records deleted, ` +
          `${duplicates.flatMap(({ uses }) => uses).length} uses in events updated, ` +
          `${apart.length} groups with matching names not fully merged`
      );
    }

    console.log(`athletes: ${await db.collection("athletes").countDocuments(UNSTAMPED)} have a country without a version`);

    if (DRY_RUN) {
      // Failing on purpose keeps migrate-mongo from recording the migration as applied.
      throw new Error("Dry run finished and wrote nothing. Run again without MIGRATION_DRY_RUN to apply it.");
    }

    await db.collection("athletes").updateMany(UNSTAMPED, { $set: { "Country.DomainVersion": COUNTRY_VERSION } });

    for (const { collection, id, set } of changes) {
      await db.collection(collection).updateOne({ _id: id }, { $set: set });
    }
    if (deletedEvent !== null) {
      await db.collection(CONFIGURE_EVENTS).deleteOne({ _id: deletedEvent });
    }

    // Duplicates are deleted last, so an interrupted run never leaves an event with an id that has lost its record, and the
    // next run finishes the work.
    const updates = new Map();
    for (const { kind, merges } of plans) {
      for (const merge of merges) {
        const values = missingValues(merge, kind);
        if (Object.keys(values).length > 0) {
          await db.collection(kind.collection).updateOne({ _id: merge.canonical.id }, { $set: values });
        }
        for (const { collection, document, path } of merge.duplicates.flatMap(({ uses }) => uses)) {
          const update = updates.get(document) ?? { collection, id: document._id, set: {} };
          update.set[`${path}.${kind.field}._id`] = merge.canonical.id;
          updates.set(document, update);
        }
      }
    }
    for (const { collection, id, set } of updates.values()) {
      await db.collection(collection).updateOne({ _id: id }, { $set: set });
    }
    for (const { kind, merges } of plans) {
      const ids = merges.flatMap(({ duplicates }) => duplicates.filter(({ record }) => record).map(({ id }) => id));
      if (ids.length > 0) {
        await db.collection(kind.collection).deleteMany({ _id: { $in: ids } });
      }
    }
  },

  async down() {
    throw new Error("This migration can't be reversed. Restore the database from the backup taken before it ran.");
  },
};
