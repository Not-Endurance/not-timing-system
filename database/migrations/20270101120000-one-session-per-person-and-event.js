// A person has one session per event. It holds the numbers they selected for a snapshot and the snapshots they sent. Two
// devices that connected at the same moment could each create one, and then only one of them was read.
//
// This merges the sessions of the same person and event into the oldest one, and adds the unique index that the app relies
// on when it creates a session with its first write:
//
// - The history has every group of every session.
// - A number that was selected in several has the earliest time that was captured for it, which is the rule the app uses.
// - A selected time that one of the sessions has in its history was sent, so it isn't selected any more.
//
// It stops if any event is live. Set MIGRATION_DRY_RUN=1 to count what would change without writing anything.

const DRY_RUN = process.env.MIGRATION_DRY_RUN === "1";

const EVENTS = "event_informations";
const SESSIONS = "event_user_sessions";
const INDEX = "one_session_per_person_and_event";

async function stopIfLive(db) {
  const live = await db.collection(EVENTS).findOne({ IsActive: true, EndDay: { $gt: new Date() } });
  if (live) {
    throw new Error(
      `Event ${live._id} is live. Deactivate it or wait until it ends, then run the migration again. Nothing was changed.`
    );
  }
}

function mergeStates(sessions) {
  const history = sessions.flatMap(({ State }) => State?.SnapshotHistory ?? []);
  const sent = new Set(
    history.flatMap(({ Entries }) => (Entries ?? []).map(({ Number, Timestamp }) => `${Number} ${Timestamp}`))
  );
  const selections = new Map();
  for (const selection of sessions.flatMap(({ State }) => State?.SnapshotSelections ?? [])) {
    if (selection.Timestamp && sent.has(`${selection.Number} ${selection.Timestamp}`)) {
      continue;
    }
    const other = selections.get(selection.Number);
    // Times are stored as HH:mm:ss, so the order of the text is the order of the times.
    if (!other || (selection.Timestamp && (!other.Timestamp || selection.Timestamp < other.Timestamp))) {
      selections.set(selection.Number, selection);
    }
  }
  return { SnapshotHistory: history, SnapshotSelections: [...selections.values()] };
}

module.exports = {
  async up(db) {
    await stopIfLive(db);

    const sessions = db.collection(SESSIONS);
    const groups = await sessions
      .aggregate([
        { $sort: { _id: 1 } },
        { $group: { _id: { user: "$UserIdentifier", event: "$EventId" }, sessions: { $push: "$$ROOT" } } },
        { $match: { "sessions.1": { $exists: true } } },
      ])
      .toArray();
    const duplicates = groups.reduce((count, group) => count + group.sessions.length - 1, 0);
    console.log(
      `${DRY_RUN ? "Dry run, nothing written. " : ""}${SESSIONS}: ${groups.length} people and events with more than one ` +
        `session, ${duplicates} duplicate sessions merged`
    );

    if (DRY_RUN) {
      // Failing on purpose keeps migrate-mongo from recording the migration as applied.
      throw new Error("Dry run finished and wrote nothing. Run again without MIGRATION_DRY_RUN to apply it.");
    }

    for (const group of groups) {
      const [kept, ...others] = group.sessions;
      await sessions.updateOne({ _id: kept._id }, { $set: { State: mergeStates(group.sessions) } });
      await sessions.deleteMany({ _id: { $in: others.map(({ _id }) => _id) } });
    }

    await sessions.createIndex({ UserIdentifier: 1, EventId: 1 }, { unique: true, name: INDEX });
  },

  // The merged sessions can't be told apart any more, so only the index is removed.
  async down(db) {
    await db.collection(SESSIONS).dropIndex(INDEX);
  },
};
