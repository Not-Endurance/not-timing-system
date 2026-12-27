// Rankings and handouts used to hold a copy of each participation. This stores the participation's id instead, so the
// participations collection is the only place a participation is kept.
//
// The copies can differ from the stored participation, so they are merged into it first:
//
// - A ranking's value wins over a different value in the participation. Officials corrected some rankings by hand.
// - A value that only the participation has is kept. Rankings were not updated on every change.
// - A handout's copy is ignored, because the app writes handouts itself.
// - A participation that no longer exists is restored from a ranking's copy, or from a handout's when no ranking has one.
//
// The migration stops before it writes anything if it can't decide: two rankings hold different corrections, an elimination
// exists only in the participation, or the copies don't have the same phases. Fix the data by hand and run it again.
//
// It also stops if any event is live. Set MIGRATION_DRY_RUN=1 to list every difference without writing anything. The
// values are only printed in a dry run, because the logs of a real run can be public.

const DOMAIN_VERSION = 2;
const DRY_RUN = process.env.MIGRATION_DRY_RUN === "1";

const PARTICIPATIONS = "event_participations";
const RANKINGS = "event_rankings";
const HANDOUTS = "event_handouts";
const EVENTS = "event_informations";

// Marks a participation that already holds the merged values. If the run is interrupted, the next one doesn't merge into it
// again: with two rankings, the one that lost would then look like the correction. Removed at the end.
const MERGED = "PointersMerged";

// Fields that belong to the stored document rather than to the participation it describes.
const DOCUMENT_FIELDS = new Set([
  "_id",
  "DomainVersion",
  "TenantId",
  "EventId",
  "IsDeleted",
  "DeletedVersion",
  "PendingNotices",
  "Emitted",
  "WriterId",
  MERGED,
]);

// Calculated from the other fields each time a participation is loaded, so a difference in them means nothing.
const CALCULATED_PHASE_FIELDS = [
  "RequiredInspectionTime",
  "OutTime",
  "LoopInterval",
  "PhaseInterval",
  "RecoveryInterval",
  "AverageLoopSpeed",
  "AveragePhaseSpeed",
  "AverageSpeed",
  "IsComplete",
];

// Null, false and a missing field are the same: the app doesn't write null or default values.
function isMissing(value) {
  return value === undefined || value === null || value === false;
}

function isPlainObject(value) {
  return value !== null && typeof value === "object" && Object.getPrototypeOf(value) === Object.prototype;
}

function clean(value) {
  if (Array.isArray(value)) {
    return value.map(clean);
  }
  if (!isPlainObject(value)) {
    return value;
  }
  const entries = Object.keys(value)
    .filter((key) => !DOCUMENT_FIELDS.has(key) && !isMissing(value[key]))
    .sort()
    .map((key) => [key, clean(value[key])]);
  return Object.fromEntries(entries);
}

function same(left, right) {
  return left?._id === right?._id && JSON.stringify(clean(left)) === JSON.stringify(clean(right));
}

function clone(value) {
  if (Array.isArray(value)) {
    return value.map(clone);
  }
  if (isPlainObject(value)) {
    return Object.fromEntries(Object.keys(value).map((key) => [key, clone(value[key])]));
  }
  return value;
}

// Every value in the copy that differs from the stored one, as { path, stored, copied }. Nested documents are compared field
// by field, so one corrected field doesn't bring the rest of its document along, unless they have different ids. Lists other than phases, and eliminations,
// are compared whole. The path of a field inside a phase starts with the phase's position.
function differences(stored, copy, path = []) {
  const found = [];
  for (const key of new Set([...Object.keys(stored), ...Object.keys(copy)])) {
    if (DOCUMENT_FIELDS.has(key)) {
      continue;
    }
    const left = stored[key];
    const right = copy[key];
    if (key !== "Eliminated" && isPlainObject(left) && isPlainObject(right) && left._id === right._id) {
      found.push(...differences(left, right, [...path, key]));
    } else if (isMissing(left) ? !isMissing(right) : isMissing(right) || !same(left, right)) {
      found.push({ path: [...path, key], stored: left, copied: right });
    }
  }
  return found;
}

function compare(stored, copy) {
  const { Phases: storedPhases = [], Total: _storedTotal, ...storedRest } = stored;
  const { Phases: copiedPhases = [], Total: _copiedTotal, ...copiedRest } = copy;
  const samePhases =
    storedPhases.length === copiedPhases.length && storedPhases.every((phase, i) => phase._id === copiedPhases[i]._id);
  if (!samePhases) {
    return null;
  }
  return [
    ...differences(storedRest, copiedRest),
    ...storedPhases.flatMap((phase, index) =>
      differences(phase, copiedPhases[index], ["Phases", index]).filter(
        (difference) => !CALCULATED_PHASE_FIELDS.includes(difference.path[2])
      )
    ),
  ];
}

function setValue(target, path, value) {
  const parent = path.slice(0, -1).reduce((node, key) => node[key], target);
  parent[path[path.length - 1]] = clone(value);
}

function show(value) {
  return isMissing(value) ? "(none)" : JSON.stringify(value);
}

function describe(path) {
  return path[0] === "Phases" ? `phase ${path[1] + 1} ${path.slice(2).join(".")}` : path.join(".");
}

// Merges the rankings' copies into the stored participation. Returns the merged document, the lines to report and the
// problems that need a person. A participation that is being restored starts from a ranking's copy, so another ranking that
// holds a different value is a problem rather than a correction.
function merge(stored, copies, isRestored) {
  const merged = clone(stored);
  const report = [];
  const problems = [];
  const winners = new Map();
  const where = `event ${stored.EventId}, number ${stored.Combination?.Number}`;
  const values = (text) => (DRY_RUN ? `: ${text}` : "");

  for (const { ranking, participation } of copies) {
    const found = compare(stored, participation);
    if (found === null) {
      problems.push(`${where}: ranking ${ranking._id} has different phases than the participation`);
      continue;
    }
    for (const { path, stored: left, copied: right } of found) {
      const field = describe(path);
      if (isMissing(right)) {
        const line = `${where}, ranking ${ranking._id}, ${field}`;
        if (path[0] === "Eliminated") {
          problems.push(`${line}: the participation is eliminated but the ranking's copy is not${values(show(left))}`);
        } else {
          report.push(`kept     ${line}${values(`${show(left)}, missing in the ranking`)}`);
        }
        continue;
      }
      if (isRestored && !isMissing(left)) {
        problems.push(
          `${where}: the participation is missing and its rankings hold different values for ${field}` +
            values(`${show(left)} and ${show(right)}`)
        );
        continue;
      }
      const winner = winners.get(field);
      if (winner === undefined) {
        winners.set(field, { path, value: right, ranking });
        report.push(`replaced ${where}, ranking ${ranking._id}, ${field}${values(`${show(left)} -> ${show(right)}`)}`);
      } else if (!same({ value: winner.value }, { value: right })) {
        problems.push(
          `${where}: rankings ${winner.ranking._id} and ${ranking._id} hold different values for ${field}` +
            values(`${show(winner.value)} and ${show(right)}`)
        );
      }
    }
  }

  for (const outer of winners.values()) {
    for (const inner of winners.values()) {
      if (outer !== inner && outer.path.every((key, index) => key === inner.path[index])) {
        problems.push(
          `${where}: rankings ${outer.ranking._id} and ${inner.ranking._id} hold different values for ${describe(outer.path)}`
        );
      }
    }
  }

  for (const { path, value } of winners.values()) {
    setValue(merged, path, value);
    if (path[0] === "Phases") {
      // They no longer match the times. The app calculates them again when it loads the participation.
      CALCULATED_PHASE_FIELDS.forEach((field) => delete merged.Phases[path[1]][field]);
      delete merged.Total;
    }
  }
  return { merged, changed: winners.size > 0, report, problems };
}

async function ensureNoLiveEvent(db) {
  const live = await db.collection(EVENTS).findOne({ IsActive: true, EndDay: { $gt: new Date() } });
  if (live) {
    throw new Error(
      `Event ${live._id} is live. Deactivate it or wait until it ends, then run the migration again. Nothing was changed.`
    );
  }
}

function group(copies) {
  const groups = new Map();
  for (const copy of copies) {
    const id = copy.participation._id;
    groups.set(id, [...(groups.get(id) ?? []), copy]);
  }
  return groups;
}

module.exports = {
  async up(db) {
    await ensureNoLiveEvent(db);

    const participations = await db.collection(PARTICIPATIONS).find({}).toArray();
    const rankings = await db.collection(RANKINGS).find({}).toArray();
    const handouts = await db.collection(HANDOUTS).find({}).toArray();
    const byId = new Map(participations.map((participation) => [participation._id, participation]));

    const report = [];
    const problems = [];
    const updated = [];
    const restored = [];

    // Entries that already have an id were converted by a run that was interrupted.
    const entries = rankings.flatMap((ranking) => (ranking.Entries ?? []).map((entry) => ({ ranking, entry })));
    const rankingCopies = group(
      entries
        .filter(({ entry }) => entry.Participation)
        .map(({ ranking, entry }) => ({ ranking, participation: entry.Participation }))
    );
    const handoutCopies = handouts.filter((handout) => handout.Participation).map((handout) => handout.Participation);

    for (const [id, copies] of rankingCopies) {
      const stored = byId.get(id);
      if (stored?.[MERGED]) {
        continue;
      }
      const result = merge(stored ?? copies[0].participation, copies, !stored);
      report.push(...result.report);
      problems.push(...result.problems);
      if (!stored) {
        report.push(`restored participation ${id} of event ${result.merged.EventId} from a ranking`);
        restored.push(result.merged);
        byId.set(id, result.merged);
      } else if (result.changed) {
        updated.push(result.merged);
      }
    }
    for (const copy of handoutCopies) {
      if (!byId.has(copy._id)) {
        report.push(`restored participation ${copy._id} of event ${copy.EventId} from a handout`);
        restored.push(copy);
        byId.set(copy._id, copy);
      }
    }

    const pointers = [
      ...entries.map(({ ranking, entry }) => ({ owner: `ranking ${ranking._id}`, eventId: ranking.EventId, item: entry })),
      ...handouts.map((handout) => ({ owner: `handout ${handout._id}`, eventId: handout.EventId, item: handout })),
    ];
    for (const { owner, eventId, item } of pointers) {
      const id = item.Participation?._id ?? item.ParticipationId;
      if (!byId.has(id)) {
        problems.push(`${owner} of event ${eventId} points to participation ${id}, which does not exist`);
      } else if (byId.get(id).EventId !== eventId) {
        problems.push(`${owner} of event ${eventId} points to participation ${id} of event ${byId.get(id).EventId}`);
      }
    }

    report.forEach((line) => console.log(line));
    console.log(
      `${DRY_RUN ? "Dry run, nothing written. " : ""}` +
        `${updated.length} participations changed and ${restored.length} restored; ` +
        `${rankings.length} rankings and ${handouts.length} handouts now point to participations`
    );
    if (problems.length > 0) {
      throw new Error(
        `${problems.length} differences need a decision. Correct the data and run again. Nothing was changed.\n` +
          problems.join("\n")
      );
    }
    if (DRY_RUN) {
      // Failing on purpose keeps migrate-mongo from recording the migration as applied.
      throw new Error("Dry run finished and wrote nothing. Run again without MIGRATION_DRY_RUN to apply it.");
    }

    for (const participation of updated) {
      await db
        .collection(PARTICIPATIONS)
        .replaceOne({ _id: participation._id }, { ...participation, [MERGED]: true });
    }
    if (restored.length > 0) {
      await db
        .collection(PARTICIPATIONS)
        .insertMany(restored.map((participation) => ({ ...participation, [MERGED]: true })));
    }
    for (const ranking of rankings) {
      const converted = (ranking.Entries ?? []).map(({ Participation, ...entry }) => ({
        ...entry,
        DomainVersion: DOMAIN_VERSION,
        ParticipationId: Participation?._id ?? entry.ParticipationId,
      }));
      await db
        .collection(RANKINGS)
        .updateOne({ _id: ranking._id }, { $set: { DomainVersion: DOMAIN_VERSION, Entries: converted } });
    }
    for (const handout of handouts) {
      await db.collection(HANDOUTS).updateOne(
        { _id: handout._id },
        {
          $set: {
            DomainVersion: DOMAIN_VERSION,
            ParticipationId: handout.Participation?._id ?? handout.ParticipationId,
          },
          $unset: { Participation: "" },
        }
      );
    }
    await db.collection(PARTICIPATIONS).updateMany({ [MERGED]: true }, { $unset: { [MERGED]: "" } });
  },

  async down() {
    throw new Error("This migration can't be reversed. Restore the database from the backup taken before it ran.");
  },
};
