// Stamps DomainVersion on the documents that 20261112120000-speed-grid-finalization-domain-version.js missed.
//
// That migration recognised each embedded document by its fields. The app doesn't write null or default values, so a
// document without one of those fields was not recognised. A ranking entry without a placing, for example, has neither Rank
// nor IsNotRanked. The code refuses to load it: "RankingEntry: stored 0, code 1".
//
// This one finds the documents by where they are stored, not by their fields. Only the stamp was missed: the other changes
// of that migration don't depend on recognising the document. A document that has a version is left alone.
//
// It has to run before 20261226120000-participation-pointers.js, which can restore a participation from a ranking's copy.

const DOMAIN_VERSION = 1;
const DRY_RUN = process.env.MIGRATION_DRY_RUN === "1";

const CORE_PARTICIPATION = ["", "Combination", "Combination.Athlete.Country", "Phases[]"];
const SETUP_COMBINATION_COUNTRY = "Combination.Athlete.Country";

// Where the documents that carry a DomainVersion are in each collection. "" is the stored document itself, and [] is every
// item of a list. Keep in step with the DTOs in NoTiming.Application.Contracts that declare DomainVersion.
// The users collection is left out: the API reads accounts from it without a stored version.
const VERSIONED = {
  configure_events: [
    "",
    "Country",
    "Competitions[]",
    ...inside("Competitions[].Phases[]", ["", "Loop"]),
    ...inside("Competitions[].Participations[]", ["", SETUP_COMBINATION_COUNTRY]),
    ...inside("Officials[]", ["", "User"]),
    ...inside("Operators[]", ["", "User"]),
    "Loops[]",
    "Combinations[].Athlete.Country",
  ],
  event_informations: ["", "Country"],
  event_participations: CORE_PARTICIPATION,
  event_rankings: ["", "Entries[]", ...inside("Entries[].Participation", CORE_PARTICIPATION)],
  event_handouts: ["", ...inside("Participation", CORE_PARTICIPATION)],
  event_officials: [""],
  event_operators: [""],
  countries: [""],
  settings: ["", "Country"],
};

function inside(parent, paths) {
  return paths.map((path) => (path === "" ? parent : `${parent}.${path}`));
}

// The dotted path of every document at the given place, such as "Entries.0.Participation". Places that are empty in this
// document are skipped.
function locate(document, path) {
  let found = [{ at: [], value: document }];
  for (const step of path === "" ? [] : path.split(".")) {
    const isList = step.endsWith("[]");
    const key = isList ? step.slice(0, -2) : step;
    found = found.flatMap(({ at, value }) => {
      const child = value[key];
      if (isList) {
        return Array.isArray(child) ? child.map((item, index) => ({ at: [...at, key, index], value: item })) : [];
      }
      return [{ at: [...at, key], value: child }];
    });
    found = found.filter(({ value }) => value !== null && typeof value === "object");
  }
  return found;
}

module.exports = {
  async up(db) {
    const counts = [];
    for (const [name, paths] of Object.entries(VERSIONED)) {
      const collection = db.collection(name);
      let stamped = 0;
      for (const document of await collection.find({}).toArray()) {
        const missing = paths
          .flatMap((path) => locate(document, path))
          .filter(({ value }) => !value.DomainVersion)
          .map(({ at }) => [[...at, "DomainVersion"].join("."), DOMAIN_VERSION]);
        if (missing.length === 0) {
          continue;
        }
        stamped += missing.length;
        if (!DRY_RUN) {
          await collection.updateOne({ _id: document._id }, { $set: Object.fromEntries(missing) });
        }
      }
      counts.push(`${name}: ${stamped}`);
    }

    console.log(`${DRY_RUN ? "Dry run, nothing written. " : ""}Versions stamped in ${counts.join("; ")}`);
    if (DRY_RUN) {
      // Failing on purpose keeps migrate-mongo from recording the migration as applied.
      throw new Error("Dry run finished and wrote nothing. Run again without MIGRATION_DRY_RUN to apply it.");
    }
  },

  // The stamps are correct for the previous version of the code too, so there is nothing to take back.
  async down() {},
};
