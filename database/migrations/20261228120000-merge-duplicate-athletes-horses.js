// Before athletes and horses had shared collections, each event created its own. The same athlete or horse is therefore stored
// many times, with a different id each time. This merges the records whose names match into one, and points every
// participation and combination that used the others at it.
//
// Names match when they differ only in case and spaces. A matching name can still be a different athlete or horse, so records
// are kept apart when:
//
// - they have different FEI ids, countries or users, or
// - they were in the same event under different numbers. An event can't have the same athlete or horse in two combinations,
//   and the app would refuse to load it.
//
// If any records in a group of matching names have to be kept apart, only those that share an FEI id are merged. The rest of
// the group is left as it is, because the name alone doesn't say which of them each record belongs to.
//
// Only the id changes in events. The name, club and FEI id that an event was held with stay as they were.
//
// It stops if any event is live. Set MIGRATION_DRY_RUN=1 to list every group without writing anything. Names are only
// printed in a dry run, because the logs of a real run can be public.

const DRY_RUN = process.env.MIGRATION_DRY_RUN === "1";

const EVENTS = "event_informations";
const PARTICIPATIONS = "event_participations";
const CONFIGURE_EVENTS = "configure_events";

const KINDS = [
  { collection: "athletes", field: "Athlete", filled: ["NameEnglish", "FeiId", "Club", "User"] },
  { collection: "horses", field: "Horse", filled: ["NameEnglish", "FeiId"] },
];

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

// One entry per id, with its stored record, if it still has one, and every copy of it in an event.
function collect(records, documents, field) {
  const byId = new Map(records.map((record) => [record._id, { id: record._id, record, uses: [] }]));
  for (const { collection, document } of documents) {
    const eventId = collection === PARTICIPATIONS ? document.EventId : document._id;
    for (const { path, combination } of combinationsOf(collection, document)) {
      const copy = combination[field];
      if (isBlank(copy?._id)) {
        continue;
      }
      if (!byId.has(copy._id)) {
        byId.set(copy._id, { id: copy._id, record: null, uses: [] });
      }
      byId.get(copy._id).uses.push({ collection, document, path, eventId, number: combination.Number, copy });
    }
  }
  return [...byId.values()];
}

// The values an entry has for a field: its record's, or those of its copies when the record has none.
function valuesOf(entry, read) {
  const stored = entry.record && read(entry.record);
  const values = isBlank(stored) ? entry.uses.map(({ copy }) => read(copy)) : [stored];
  return values.filter((value) => !isBlank(value)).map((value) => String(value).trim());
}

const feiIds = (entry) => valuesOf(entry, (x) => x.FeiId);

function reasonsToKeepApart(entries) {
  const differ = (read) => new Set(entries.flatMap((entry) => valuesOf(entry, read))).size > 1;
  const reasons = [];
  if (differ((x) => x.FeiId)) {
    reasons.push("different FEI ids");
  }
  if (differ((x) => x.Country?._id)) {
    reasons.push("different countries");
  }
  if (differ((x) => x.User?._id)) {
    reasons.push("different users");
  }

  const starts = new Map();
  for (const entry of entries) {
    for (const { eventId, number } of entry.uses) {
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

// An id without a record has only its copies to go by. If they have different names, it isn't matched to anything.
function entryKey(entry) {
  if (entry.record) {
    return nameKey(entry.record.Name);
  }
  const keys = new Set(entry.uses.map(({ copy }) => nameKey(copy.Name)));
  return keys.size === 1 ? [...keys][0] : null;
}

// The record that stays: one that exists, then one linked to a user, then one with an FEI id, then the one used most.
function chooseCanonical(entries) {
  const rank = (entry) => [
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

function plan(entries) {
  const merges = [];
  const apart = [];
  for (const group of groupBy(entries, entryKey).filter((x) => x.length > 1)) {
    const reasons = reasonsToKeepApart(group);
    if (reasons.length === 0) {
      merges.push(group);
      continue;
    }
    const sameFeiId = groupBy(group, (entry) => {
      const ids = new Set(feiIds(entry));
      return ids.size === 1 ? [...ids][0] : null;
    }).filter((x) => x.length > 1 && reasonsToKeepApart(x).length === 0);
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

// Values that only a duplicate has. The canonical record's own values are never replaced.
function missingValues({ canonical, duplicates }, fields) {
  const found = {};
  for (const field of canonical.record ? fields : []) {
    const source = duplicates.find(({ record }) => record && !isBlank(record[field]));
    if (isBlank(canonical.record[field]) && source) {
      found[field] = source.record[field];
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

    const documents = [];
    for (const collection of [PARTICIPATIONS, CONFIGURE_EVENTS]) {
      for (const document of await db.collection(collection).find({}).toArray()) {
        documents.push({ collection, document });
      }
    }

    const plans = [];
    for (const kind of KINDS) {
      const records = await db.collection(kind.collection).find({}).toArray();
      const { merges, apart } = plan(collect(records, documents, kind.field));
      plans.push({ kind, merges });

      const duplicates = merges.flatMap((merge) => merge.duplicates);
      const deleted = duplicates.filter(({ record }) => record).length;
      if (DRY_RUN) {
        for (const merge of merges) {
          const filled = Object.keys(missingValues(merge, kind.filled));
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

    if (DRY_RUN) {
      // Failing on purpose keeps migrate-mongo from recording the migration as applied.
      throw new Error("Dry run finished and wrote nothing. Run again without MIGRATION_DRY_RUN to apply it.");
    }

    // Duplicates are deleted last, so an interrupted run never leaves an event with an id that has lost its record, and the
    // next run finishes the work.
    const updates = new Map();
    for (const { kind, merges } of plans) {
      for (const merge of merges) {
        const values = missingValues(merge, kind.filled);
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
