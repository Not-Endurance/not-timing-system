// Corrects past events that were imported from the desktop app's files, and restores one that was lost.
//
// The values come from those files (judge.json) and from the results that the national federation published:
//
// - Every time in 14 events was stored one hour late.
// - A category stored as 0 is replaced by the category of the participation's ranking.
// - A distance that lost its decimal point, or was multiplied, is replaced by the sum of the participation's phases.
// - Clubs and the roles of officials were lost.
// - Some eliminations, placings and times differ from the published results.
// - Six participations of 26 June 2022 were imported without times.
// - Asenovgrad 2025 is no longer in the database. data/asenovgrad-2025.json holds it as it was exported in April 2026. Names
//   are read from other documents that have them, because this repository is public.
//
// The category and distance rules apply to every participation. Everything else is found by event id and start number, and an
// event that isn't in the database is skipped, so a new database is not affected. Every value is set rather than calculated from the wrong one, or is checked
// first, so an interrupted run can be repeated.
//
// It stops before it writes anything if an event is live, if a participation doesn't start at either the wrong or the right
// time, or if a club or some of the documents that the restored event takes names from are missing. Set MIGRATION_DRY_RUN=1 to count the changes without writing anything.

const restored = require("../data/asenovgrad-2025.json");

const DRY_RUN = process.env.MIGRATION_DRY_RUN === "1";

const EVENTS = "event_informations";
const PARTICIPATIONS = "event_participations";
const RANKINGS = "event_rankings";
const OFFICIALS = "event_officials";

const HOUR = 60 * 60 * 1000;
const MINUTE = 60 * 1000;

const SHIFTED_PHASE_FIELDS = [
  "StartTime",
  "ArriveTime",
  "PresentTime",
  "RepresentTime",
  "RequiredInspectionTime",
  "OutTime",
];

// The app calculates these again when it loads a participation, so they are removed when a time is replaced.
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

// By event id. Participations are listed by start number.
//
// - starts: the right first start of each participation. They are stored one hour later.
// - clubs: by the id of the shared club, or by name when there is no shared club.
// - roles: the ids of the officials that have the role.
// - times: published times that replace the stored ones, by the phase's position.
const IMPORTED_EVENTS = {
  // 2022-06-25
  388909985: {
    starts: {
      "2022-06-25T03:00:00Z": [1, 2],
      "2022-06-25T03:30:00Z": [4, 6, 9, 10, 15, 19, 20, 22, 23, 24],
    },
    times: {
      4: {
        0: { PresentTime: "2022-06-25T06:06:37Z" },
      },
      6: {
        0: { PresentTime: "2022-06-25T06:07:06Z" },
        1: { PresentTime: "2022-06-25T09:33:45Z" },
        2: { PresentTime: "2022-06-25T11:56:00Z" },
      },
      9: {
        0: { ArriveTime: "2022-06-25T06:29:42Z", PresentTime: "2022-06-25T06:32:16Z" },
        1: { PresentTime: "2022-06-25T10:09:09Z" },
      },
      10: {
        0: { PresentTime: "2022-06-25T06:17:42Z" },
      },
      15: {
        1: { ArriveTime: "2022-06-25T10:23:20Z" },
        2: { ArriveTime: "2022-06-25T12:52:48Z" },
      },
      19: {
        0: { PresentTime: "2022-06-25T06:17:38Z" },
        1: { PresentTime: "2022-06-25T09:49:15Z" },
        2: { ArriveTime: "2022-06-25T12:06:51Z" },
      },
      20: {
        1: { PresentTime: "2022-06-25T09:39:20Z" },
        2: { ArriveTime: "2022-06-25T12:18:57Z" },
      },
      22: {
        0: { ArriveTime: "2022-06-25T06:30:50Z", PresentTime: "2022-06-25T06:36:24Z" },
        1: { ArriveTime: "2022-06-25T10:27:55Z", PresentTime: "2022-06-25T10:33:08Z" },
        2: { ArriveTime: "2022-06-25T12:58:33Z" },
      },
      23: {
        0: { ArriveTime: "2022-06-25T06:29:44Z", PresentTime: "2022-06-25T06:32:13Z" },
        1: { PresentTime: "2022-06-25T10:09:06Z" },
      },
    },
  },
  // 2022-06-26
  238616552: {
    starts: {
      "2022-06-26T03:00:00Z": [1, 2, 15, 24, 36, 49, 71],
    },
    times: {
      1: {
        0: { PresentTime: "2022-06-26T05:47:50Z" },
      },
      2: {
        2: { ArriveTime: "2022-06-26T12:30:22Z" },
      },
      15: {
        0: { PresentTime: "2022-06-26T05:59:08Z" },
      },
      19: {
        0: { StartTime: "2022-06-26T04:30:00Z", ArriveTime: "2022-06-26T06:08:40Z", PresentTime: "2022-06-26T06:11:13Z" },
        1: { StartTime: "2022-06-26T06:51:13Z", ArriveTime: "2022-06-26T08:25:48Z", PresentTime: "2022-06-26T08:30:12Z" },
      },
      26: {
        0: { StartTime: "2022-06-26T04:30:00Z", ArriveTime: "2022-06-26T06:30:45Z", PresentTime: "2022-06-26T06:33:21Z" },
        1: { StartTime: "2022-06-26T07:13:21Z", ArriveTime: "2022-06-26T09:06:31Z", PresentTime: "2022-06-26T09:12:41Z" },
      },
      36: {
        0: { ArriveTime: "2022-06-26T06:38:44Z", PresentTime: "2022-06-26T06:41:25Z" },
      },
      42: {
        0: { StartTime: "2022-06-26T04:30:00Z", ArriveTime: "2022-06-26T06:08:41Z", PresentTime: "2022-06-26T06:10:47Z" },
        1: { StartTime: "2022-06-26T06:50:47Z", ArriveTime: "2022-06-26T08:25:45Z", PresentTime: "2022-06-26T08:30:17Z" },
      },
      49: {
        0: { ArriveTime: "2022-06-26T05:58:30Z", PresentTime: "2022-06-26T06:05:28Z" },
      },
      52: {
        0: { StartTime: "2022-06-26T04:30:00Z", ArriveTime: "2022-06-26T06:30:43Z", PresentTime: "2022-06-26T06:32:10Z" },
        1: { StartTime: "2022-06-26T07:12:10Z", ArriveTime: "2022-06-26T09:06:27Z", PresentTime: "2022-06-26T09:10:04Z" },
      },
      69: {
        0: { StartTime: "2022-06-26T04:30:00Z", ArriveTime: "2022-06-26T06:30:42Z", PresentTime: "2022-06-26T06:34:35Z" },
        1: { StartTime: "2022-06-26T07:14:35Z", ArriveTime: "2022-06-26T09:06:25Z", PresentTime: "2022-06-26T09:12:17Z" },
      },
      71: {
        0: { PresentTime: "2022-06-26T06:44:40Z" },
      },
      74: {
        0: { StartTime: "2022-06-26T04:30:00Z", ArriveTime: "2022-06-26T06:30:44Z", PresentTime: "2022-06-26T06:33:23Z" },
        1: { StartTime: "2022-06-26T07:13:23Z", ArriveTime: "2022-06-26T09:06:34Z", PresentTime: "2022-06-26T09:12:40Z" },
      },
    },
  },
  // 2023-04-08
  687541991: {
    starts: {
      "2023-04-08T04:30:00Z": [2, 5, 32, 38, 39, 51, 61, 71, 72, 77, 78],
      "2023-04-08T05:00:00Z": [1, 12, 24, 26, 48, 49, 60, 67, 74, 80],
    },
    clubs: {
      1664191440: [1],
      467487397: [2, 5, 12, 24, 26, 32, 38, 39, 48, 49, 51, 60, 61, 67, 72, 74, 77, 78, 80],
      "Румъния": [71],
    },
    roles: {
      GroundJuryPresident: [1850457604],
      VeterinaryCommissionPresident: [1850457605],
      GroundJury: [1850457606],
    },
  },
  // 2023-04-22
  536984650: {
    starts: {
      "2023-04-22T05:00:00Z": [16, 39, 61],
      "2023-04-22T06:00:00Z": [5, 24, 26, 32, 38, 60, 67, 71, 72, 78, 80],
      "2023-04-22T06:15:00Z": [48, 74],
    },
    clubs: {
      1876396920: [16, 38, 39, 61],
      2100821768: [5, 24, 26, 32, 60],
      829426604: [48, 72, 74],
    },
    roles: {
      GroundJuryPresident: [1850457609],
      VeterinaryCommissionPresident: [1850457610],
      GroundJury: [1850457611],
    },
  },
  // 2023-05-13
  1471158099: {
    starts: {
      "2023-05-13T04:00:00Z": [1, 19, 44, 54, 57, 67, 74, 77],
      "2023-05-13T04:30:00Z": [3, 13, 21, 23, 26, 39, 50, 53, 66, 71, 72, 80],
      "2023-05-13T05:00:00Z": [24, 28, 48, 52, 60, 61, 68, 69],
    },
    clubs: {
      1664191440: [57],
      1876396920: [1, 52, 54],
      2100821768: [3, 28, 39, 60, 66, 67, 74, 77],
      467487397: [13, 19, 21, 23, 26, 44, 50, 53, 72, 80],
      829426604: [24, 48],
      "ККС Хан Кубрат": [71],
      "ККС Шумен": [61],
      "ККС Шумен 2010": [68],
    },
    roles: {
      GroundJuryPresident: [1850457614],
      VeterinaryCommissionPresident: [1850457615],
      GroundJury: [1850457616],
    },
  },
  // 2023-07-22
  1789289536: {
    starts: {
      "2023-07-22T03:00:00Z": [16, 19, 32, 36, 39, 53, 61, 68],
      "2023-07-22T03:45:00Z": [1, 2, 5, 21, 40, 54, 60, 69, 71, 72, 74, 77, 78, 80],
      "2023-07-22T04:00:00Z": [28, 52, 76],
    },
    clubs: {
      1520804049: [39],
      1876396920: [16, 19, 54, 69, 71],
      2100821768: [1, 5, 40, 60, 77, 78, 80],
      218812614: [28, 76],
      467487397: [32, 53, 61],
      "Dubai": [68],
      "Дубай": [2],
      "ККС Васил Левски": [36, 52],
      "ККС Хан Кубрат": [72],
      "ККС Цар Асен": [21, 74],
    },
    roles: {
      GroundJuryPresident: [1850457619],
      VeterinaryCommissionPresident: [1850457620],
      GroundJury: [1850457621],
    },
  },
  // 2023-10-21
  535563679: {
    starts: {
      "2023-10-21T05:00:00Z": [2, 21, 28, 53, 60, 74, 76],
      "2023-10-21T06:00:00Z": [5, 40, 61, 71, 80],
      "2023-10-21T06:30:00Z": [9, 13, 15, 32, 68, 78],
    },
    clubs: {
      1520804049: [2, 13, 68, 78],
      1876396920: [9, 32],
      2100821768: [5, 40, 61, 71, 74, 76, 80],
      467487397: [21, 60],
      829426604: [15, 28, 53],
    },
    roles: {
      GroundJuryPresident: [1850457624],
      VeterinaryCommissionPresident: [1850457625],
      GroundJury: [1850457626],
    },
  },
  // 2024-04-06
  898218096: {
    starts: {
      "2024-04-06T04:30:00Z": [5, 30, 38, 44, 48, 67],
      "2024-04-06T05:00:00Z": [4, 9, 12, 24, 26, 49, 51, 57, 69],
    },
    clubs: {
      1876396920: [9, 26, 38],
      2100821768: [5, 30, 48, 51, 57],
      467487397: [4, 12, 24, 44, 49, 67],
      "Румъния": [69],
    },
    roles: {
      GroundJuryPresident: [1850457629],
      VeterinaryCommissionPresident: [1850457630],
      GroundJury: [1850457632],
    },
  },
  // 2024-04-27
  1418514499: {
    starts: {
      "2024-04-27T04:00:00Z": [19, 29, 45, 48, 49],
      "2024-04-27T05:00:00Z": [4, 5, 9, 12, 20, 23, 24, 26, 30, 33, 38, 39, 44, 50, 55, 57, 79],
      "2024-04-27T06:00:00Z": [17, 35],
    },
    clubs: {
      1085490025: [4, 38, 55, 57],
      1876396920: [9, 24, 26, 33, 48],
      2100821768: [5, 20, 30, 44, 50, 79],
      446901959: [12, 23],
      467487397: [19, 29, 39, 49],
      829426604: [17, 35, 45],
    },
    roles: {
      GroundJuryPresident: [1850457636],
      VeterinaryCommissionPresident: [1850457637],
      GroundJury: [1850457638],
    },
  },
  // 2024-06-07
  988236819: {
    starts: {
      "2024-06-07T03:00:00Z": [6, 7, 21, 22, 23, 30],
      "2024-06-07T03:30:00Z": [26, 44],
    },
    clubs: {
      1520804049: [23],
      1876396920: [6, 7, 26, 44],
      2100821768: [21, 22, 30],
    },
    roles: {
      GroundJuryPresident: [1850457641],
      VeterinaryCommissionPresident: [1850457642],
      GroundJury: [1850457644, 1850457645],
    },
  },
  // 2024-06-08
  814701915: {
    starts: {
      "2024-06-08T03:00:00Z": [1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 12, 13],
      "2024-06-08T03:30:00Z": [38, 42, 55, 59],
    },
    clubs: {
      1520804049: [13],
      1876396920: [6, 7],
      2100821768: [2, 3, 11, 38, 42, 55, 59],
      446901959: [1],
      467487397: [4, 5, 12],
    },
    roles: {
      GroundJuryPresident: [1850457648],
      VeterinaryCommissionPresident: [1850457649],
      GroundJury: [1850457651, 1850457652],
    },
  },
  // 2024-06-29
  1128417682: {
    starts: {
      "2024-06-29T03:00:00Z": [24, 48, 50],
      "2024-06-29T04:00:00Z": [4, 5, 9, 12, 30, 42, 44, 59, 67, 77],
    },
    clubs: {
      1085490025: [24, 48],
      1876396920: [4, 9, 12, 44, 50, 59, 67],
      2100821768: [5, 30, 42, 77],
    },
    roles: {
      GroundJuryPresident: [1850457655],
      VeterinaryCommissionPresident: [1850457656],
      GroundJury: [1850457657],
    },
  },
  // 2024-07-27
  746304047: {
    starts: {
      "2024-07-27T03:00:00Z": [24, 26, 48, 59],
      "2024-07-27T04:00:00Z": [1, 4, 12, 42, 44, 77],
      "2024-07-27T04:15:00Z": [20, 30, 38, 50],
    },
    clubs: {
      1085490025: [24, 48],
      1876396920: [26],
      2100821768: [1, 4, 44, 77],
      218812614: [12, 20, 30, 38, 42, 50],
      467487397: [59],
    },
    roles: {
      GroundJuryPresident: [1850457660],
      VeterinaryCommissionPresident: [1850457661],
      GroundJury: [1850457662],
    },
  },
  // 2024-08-24
  154694528: {
    starts: {
      "2024-08-24T03:30:00Z": [42, 44, 48, 50],
      "2024-08-24T04:30:00Z": [1, 4, 5, 9, 12, 19, 35, 38, 57, 69, 77],
    },
    clubs: {
      1085490025: [44, 50],
      1876396920: [9, 35],
      2100821768: [1, 4, 5, 12, 19, 38, 57, 77],
      446901959: [42],
      467487397: [48],
    },
    roles: {
      GroundJuryPresident: [1850457666],
      VeterinaryCommissionPresident: [1850457667],
      GroundJury: [1850457668, 1850457669],
    },
  },
  // 2024-10-26, imported from a newer file with the right times
  1178656861: {
    roles: {
      GroundJuryPresident: [1],
      GroundJury: [2],
      Steward: [3, 4],
      VeterinaryCommissionPresident: [5],
    },
  },
};

const FAILED_TO_QUALIFY = { gait: [2], metabolic: [3], outOfTime: [8], failedToComplete: [9] };

const ELIMINATIONS = [
  { event: 388909985, number: 22, codes: FAILED_TO_QUALIFY.metabolic },
  { event: 388909985, number: 24, codes: FAILED_TO_QUALIFY.metabolic },
  { event: 238616552, number: 2, codes: FAILED_TO_QUALIFY.outOfTime },
  { event: 238616552, number: 26, codes: FAILED_TO_QUALIFY.gait },
  // The app requires a reason for this code. The file and the published results give none.
  { event: 1471158099, number: 80, codes: FAILED_TO_QUALIFY.failedToComplete, reason: "Failed to complete" },
  { event: 1128417682, number: 44, codes: FAILED_TO_QUALIFY.outOfTime },
  { event: 746304047, number: 50, codes: FAILED_TO_QUALIFY.metabolic },
];

// The published place of each start number.
const PLACINGS = [
  { event: 238616552, ranking: 2140632000, places: { 69: 1, 52: 2, 74: 3, 26: 4 } },
  { event: 1789289536, ranking: 2140632020, places: { 60: 1, 74: 2 } },
  { event: 1178656861, ranking: 7, places: { 29: 1, 39: 2 } },
  { event: 378023333, ranking: 2140631996, places: { 24: 4, 74: 5 } },
  { event: 137220562, ranking: 1103646765, places: { 25: 1, 21: 2, 22: 3, 24: 4, 23: 5 } },
];

const RANKING_CATEGORIES = [{ event: 1178656861, ranking: 8, category: "Companion" }];

async function ensureNoLiveEvent(db) {
  const live = await db.collection(EVENTS).findOne({ IsActive: true, EndDay: { $gt: new Date() } });
  if (live) {
    throw new Error(
      `Event ${live._id} is live. Deactivate it or wait until it ends, then run the migration again. Nothing was changed.`
    );
  }
}

function byNumber(lists) {
  return new Map(Object.entries(lists ?? {}).flatMap(([value, numbers]) => numbers.map((number) => [number, value])));
}

function clubReader(clubs) {
  const byId = new Map(clubs.map((club) => [String(club._id), club]));
  return (club) => {
    if (!/^\d+$/.test(club)) {
      return { _id: 0, TenantId: "nts", Name: club };
    }
    const { _id, TenantId, Name } = byId.get(String(club)) ?? {};
    if (_id === undefined) {
      throw new Error(`Club ${club} is not in the database. Nothing was changed.`);
    }
    return { _id, TenantId, Name };
  };
}

// The hour to take off a participation's times: none if an earlier run already did.
function hoursLate(participation, start) {
  const stored = participation.Phases[0].StartTime;
  if (start === undefined || !stored) {
    return 0;
  }
  const late = (stored - new Date(start)) / HOUR;
  if (late !== 0 && late !== 1) {
    throw new Error(
      `Event ${participation.EventId}, number ${participation.Combination.Number} starts at ${stored.toISOString()}, ` +
        `but should start at ${start} or one hour later. Nothing was changed.`
    );
  }
  return late;
}

function shiftTimes(participation, late) {
  const shift = (target, field) => {
    if (target?.[field]) {
      target[field] = new Date(target[field] - late * HOUR);
    }
  };
  participation.Phases.forEach((phase) => SHIFTED_PHASE_FIELDS.forEach((field) => shift(phase, field)));
  shift(participation.Total, "LastArriveTime");
}

function outTime({ PresentTime: present, RepresentTime: represent, Rest: rest }) {
  const time = represent ?? present;
  return time && rest ? time.getTime() + rest * MINUTE : null;
}

function replaceTimes(participation, times) {
  const { Phases: phases } = participation;
  for (const [position, values] of Object.entries(times)) {
    const phase = phases[position];
    const next = phases[Number(position) + 1];
    const before = outTime(phase);
    for (const [field, value] of Object.entries(values)) {
      phase[field] = new Date(value);
    }
    // The next phase starts when the rest ends, unless an official changed it.
    if (next?.StartTime && before !== null && next.StartTime.getTime() === before) {
      next.StartTime = new Date(outTime(phase));
    }
  }
  phases.forEach((phase) => CALCULATED_PHASE_FIELDS.forEach((field) => delete phase[field]));
  delete participation.Total;
}

// The two rankings of a young rider can have different categories. The one that isn't Senior is the rider's.
function categoryReader(rankings) {
  const categories = new Map();
  for (const { Category: category, Entries: entries = [] } of rankings) {
    for (const { ParticipationId: id } of entries) {
      if (!categories.has(id) || categories.get(id) === "Senior") {
        categories.set(id, category);
      }
    }
  }
  return (id) => categories.get(id);
}

function correctParticipation(participation, readCategory, readClub) {
  const { EventId: event, Combination: combination, Phases: phases } = participation;
  const { starts, clubs, times } = IMPORTED_EVENTS[event] ?? {};
  const number = combination.Number;

  const late = hoursLate(participation, byNumber(starts).get(number));
  if (late > 0) {
    shiftTimes(participation, late);
  }
  if (times?.[number]) {
    replaceTimes(participation, times[number]);
  }
  if (participation.Category === "0" && readCategory(participation._id)) {
    participation.Category = readCategory(participation._id);
  }
  const distance = phases.reduce((sum, phase) => sum + phase.Length, 0);
  if (Math.abs(Number(combination.Distance) - distance) > 0.05) {
    combination.Distance = String(Number(distance.toFixed(2)));
  }
  const club = byNumber(clubs).get(number);
  if (club !== undefined && !combination.Athlete.Club) {
    combination.Athlete.Club = readClub(club);
  }
  const elimination = ELIMINATIONS.find((x) => x.event === event && x.number === number);
  if (elimination) {
    participation.Eliminated = {
      Code: "FTQ",
      Reason: elimination.reason ?? null,
      FtqCodes: elimination.codes,
      DqCodes: null,
    };
  }
}

function correctRanking(ranking, numbers) {
  const isThis = (x) => x.event === ranking.EventId && x.ranking === ranking._id;
  const placing = PLACINGS.find(isThis);
  for (const entry of placing ? ranking.Entries : []) {
    entry.Rank = placing.places[numbers.get(entry.ParticipationId)] ?? entry.Rank;
  }
  ranking.Category = RANKING_CATEGORIES.find(isThis)?.category ?? ranking.Category;
}

function correctOfficial(official) {
  const roles = Object.entries(IMPORTED_EVENTS[official.EventId]?.roles ?? {});
  official.Role = roles.find(([, ids]) => ids.includes(official._id))?.[0] ?? official.Role;
}

function corrected(document, correct) {
  const copy = structuredClone(document);
  correct(copy);
  return copy;
}

// The update that writes only the fields that changed, or null if none did.
function differences(document, copy) {
  const isChanged = (field) => JSON.stringify(document[field]) !== JSON.stringify(copy[field]);
  const fields = [...new Set([...Object.keys(document), ...Object.keys(copy)])].filter(isChanged);
  if (fields.length === 0) {
    return null;
  }
  const set = fields.filter((field) => field in copy).map((field) => [field, copy[field]]);
  const unset = fields.filter((field) => !(field in copy)).map((field) => [field, ""]);
  return {
    _id: document._id,
    update: {
      ...(set.length > 0 && { $set: Object.fromEntries(set) }),
      ...(unset.length > 0 && { $unset: Object.fromEntries(unset) }),
    },
  };
}

function parseDates(value) {
  return JSON.parse(JSON.stringify(value), (_, x) => (typeof x?.$date === "string" ? new Date(x.$date) : x));
}

// Reads the names and ids that the restored event shares with other documents. Returns null if it doesn't have to be restored.
async function planRestore(db, participations, readClub) {
  const event = parseDates(restored.event);
  if (await db.collection(EVENTS).findOne({ _id: event._id })) {
    return null;
  }
  const byId = new Map(participations.map((participation) => [participation._id, participation]));
  const officialsById = new Map((await db.collection(OFFICIALS).find({}).toArray()).map((x) => [x._id, x]));

  const isKnown = [
    ...restored.participations
      .flatMap(({ Combination: { Athlete: athlete, Horse: horse } }) => [athlete, horse])
      .filter(({ SameAs: id }) => id !== undefined)
      .map(({ SameAs: id }) => byId.has(id)),
    ...restored.officials.map(({ SameNameAs: id }) => officialsById.has(id)),
  ];
  if (!isKnown.includes(true)) {
    return null;
  }
  if (isKnown.includes(false)) {
    throw new Error(`Event ${event._id} can't be restored: documents that have its names are missing. Nothing was changed.`);
  }

  // Old copies have the id 0, which doesn't say who it is. They get the id that the restored event has.
  const identified = [];
  const resolve = (field, { SameAs: id, _id, ...own }) => {
    if (id === undefined) {
      return { _id, ...own };
    }
    const copy = byId.get(id).Combination[field];
    if (copy._id !== 0) {
      return { ...copy, ...own };
    }
    identified.push({ field, source: id, name: copy.Name, id: _id });
    return { ...copy, ...own, _id };
  };
  return {
    event,
    identified,
    participations: parseDates(restored.participations).map((participation) => {
      const { Athlete: athlete, Horse: horse } = participation.Combination;
      const combination = {
        ...participation.Combination,
        Athlete: resolve("Athlete", { ...athlete, Club: readClub(String(athlete.Club)) }),
        Horse: resolve("Horse", horse),
      };
      return { ...participation, Combination: combination };
    }),
    rankings: parseDates(restored.rankings),
    officials: restored.officials.map(({ SameNameAs: id, ...official }) => ({
      ...official,
      Name: officialsById.get(id).Name,
    })),
  };
}

async function restore(db, { event, identified, participations, rankings, officials }) {
  for (const { field, source, name, id } of identified) {
    const set = { $set: { [`Combination.${field}._id`]: id } };
    const copies = { _id: { $ne: source }, [`Combination.${field}._id`]: 0, [`Combination.${field}.Name`]: name };
    await db.collection(PARTICIPATIONS).updateMany(copies, set);
    // The document the name was read from is updated last. While its id is 0, a repeated run finds the other copies again.
    await db.collection(PARTICIPATIONS).updateOne({ _id: source }, set);
  }
  // The event is written last, so an interrupted run restores it again.
  for (const [collection, documents] of [
    [PARTICIPATIONS, participations],
    [RANKINGS, rankings],
    [OFFICIALS, officials],
    [EVENTS, [event]],
  ]) {
    for (const document of documents) {
      await db.collection(collection).replaceOne({ _id: document._id }, document, { upsert: true });
    }
  }
}

module.exports = {
  async up(db) {
    await ensureNoLiveEvent(db);

    const participations = await db.collection(PARTICIPATIONS).find({}).toArray();
    const rankings = await db.collection(RANKINGS).find({}).toArray();
    const officials = await db.collection(OFFICIALS).find({}).toArray();
    const readClub = clubReader(await db.collection("clubs").find({}).toArray());
    // The placings don't matter here, so no start numbers are given.
    const readCategory = categoryReader(rankings.map((ranking) => corrected(ranking, (x) => correctRanking(x, new Map()))));
    const numbers = new Map(participations.map(({ _id, Combination }) => [_id, Combination.Number]));

    const updates = [
      [PARTICIPATIONS, participations, (x) => correctParticipation(x, readCategory, readClub)],
      [RANKINGS, rankings, (x) => correctRanking(x, numbers)],
      [OFFICIALS, officials, correctOfficial],
    ].map(([collection, documents, correct]) => [
      collection,
      documents.map((document) => differences(document, corrected(document, correct))).filter((x) => x !== null),
    ]);
    const missing = await planRestore(db, participations, readClub);

    for (const [collection, changes] of updates) {
      console.log(`${DRY_RUN ? "Dry run, nothing written. " : ""}${collection}: ${changes.length} corrected`);
    }
    console.log(
      missing
        ? `event ${missing.event._id} is missing and is restored, ${missing.identified.length} names without an id get one`
        : "no event to restore"
    );
    if (DRY_RUN) {
      // Failing on purpose keeps migrate-mongo from recording the migration as applied.
      throw new Error("Dry run finished and wrote nothing. Run again without MIGRATION_DRY_RUN to apply it.");
    }

    for (const [collection, changes] of updates) {
      for (const { _id, update } of changes) {
        await db.collection(collection).updateOne({ _id }, update);
      }
    }
    if (missing) {
      await restore(db, missing);
    }
  },

  async down() {
    throw new Error("This migration can't be reversed. Restore the database from the backup taken before it ran.");
  },
};
