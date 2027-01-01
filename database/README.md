# NTS database migrations

MongoDB migrations for the `nts` database, run with [migrate-mongo](https://github.com/seppevs/migrate-mongo) (pinned to 14.0.7).

## How they run

- The CD workflows (`.github/workflows/nts-cd-staging.yaml` and `nts-cd-production.yaml`) run `npm run migrate:up` in a `migrate-mongo` job. The deploy job waits for it, so new code is never deployed ahead of its data.
- Between the migration step and the Web App swap, the previous version can still be serving requests against migrated data. We accept failures in that window; the workflows don't stop the app.
- The `migrate-mongo` job runs in the `staging` or `production` GitHub environment and reads `MONGO_CONNECTION_STRING` from that environment's secrets. Both environments define the same secret name with their own value. A missing secret fails the job before any migration runs.
- Applied migrations are recorded in the `changelog` collection. `migrate:up` skips anything already applied, so running it on every deploy is safe.

## Adding a migration

```bash
npm ci --prefix database
npx --prefix database migrate-mongo create <short-description>
```

Each migration exports `up(db)` and `down(db)`. A migration that changes stored data ships in the same change as the code that reads the new shape, and it runs before that code deploys.

Every persisted document carries a `DomainVersion`. The code refuses to load a document whose version is missing or different, so old code can't read migrated data and new code can't read unmigrated data. A migration that changes a persisted shape must stamp the new version on every document it touches.

## The speed grid and finalization migration

`20261112120000-speed-grid-finalization-domain-version.js` does four things:

- Converts the old min and max speed values to the phase average limit, and replaces `Ruleset` with `EnglishNames`.
- Stamps `DomainVersion` on every persisted document, including embedded ones.
- Finalizes past events whose rankings already have every placing stored. Other past events are finalized by the finalization job (03:00 and 15:00 UTC) once it has placed them.
- Refuses to run while an event is live. Deactivate the event or wait until it ends first.

Before production, take a backup and run the migration against a copy of it first. Set MIGRATION_DRY_RUN=1 to count what would change. The run then fails on purpose, so migrate-mongo doesn't record the migration as applied:

```bash
MIGRATION_DRY_RUN=1 npm run migrate:up --prefix database
```

## The missing domain versions migration

`20261226110000-missing-domain-versions.js` stamps `DomainVersion` on the documents that the speed grid migration missed. That migration recognised embedded documents by their fields, but the app doesn't write null or default values. A ranking entry without a placing was therefore skipped, and the app refused to load its event with `RankingEntry: stored 0, code 1`. This one goes by where a document is stored, and leaves documents that have a version alone.

## The participation pointers migration

`20261226120000-participation-pointers.js` replaces the participation copies inside rankings and handouts with the participation's id. Before it drops a copy, it merges it into `event_participations`:

- A ranking's value wins over a different value in the participation.
- A value that only the participation has is kept.
- A handout's copy is ignored.
- A participation that no longer exists is restored from a copy.

It stops before writing anything if an event is live, if two rankings hold different corrections, if only the participation is eliminated, or if a copy has different phases. Correct the data by hand and run it again.

Before production, take a backup and dry run it against a copy of production. The dry run lists every difference by event and start number, with both values:

```bash
MIGRATION_DRY_RUN=1 npm run migrate:up --prefix database
```

A dry run stops at the first pending migration that supports it, so apply the older migrations to the copy first. A real run prints which fields changed but not their values, because its logs can be public.

## The duplicate athletes and horses migration

`20261228120000-merge-duplicate-athletes-horses.js` merges athletes, and horses, whose names match apart from case and spaces. Each event used to create its own. The participations and combinations that used a duplicate get the id of the record that stays, and the duplicates are deleted.

- The record that stays is one linked to a user, then one with an FEI id, then the one used most. It takes the English name, FEI id, club or user that only a duplicate has.
- Events keep the name, club and FEI id they were held with. Only the id changes.
- Old events stored the id 0 for every athlete, and other ids that no longer have a record. Those are matched by name. If the event used the English name, it also matches the record with that English name.
- Records with different FEI ids, countries or users are kept apart. So are records in the setup of one event under different numbers, because the app refuses to load a setup with the same athlete or horse in two combinations. In such a group only the records that share an FEI id are merged.
- Three athletes that these rules can't merge are corrected by record id first: a mistyped FEI id, a wrong country, and a test event that was never started, which is deleted.
- It stamps `DomainVersion` on the country inside each athlete. The earlier migrations left out the `athletes` collection, and the app refused to load it.

It refuses to run while an event is live, and it can't be reversed. Take a backup and dry run it first. The dry run lists each group it would merge (`merge`) and each group it leaves for a person to look at (`check`):

```bash
MIGRATION_DRY_RUN=1 npm run migrate:up --prefix database
```

The dry run prints names, so run it on your own computer. A real run prints only counts.

## Running against a database locally

Set `MONGO_CONNECTION_STRING` to the target connection string in your shell for this session, then run:

```bash
npm run migrate:status --prefix database
npm run migrate:up --prefix database
```

Don't point local runs at production unless you mean to change production.

## The imported events correction

`20261230120000-correct-imported-events.js` corrects past events that were imported from the desktop app's files. Every time in 14 events was an hour late, and categories, distances, clubs and the roles of officials were wrong or missing in several. It also takes the eliminations, placings and times that the national federation published where they differ.

It restores Asenovgrad 2025, which was lost, from `data/asenovgrad-2025.json`. This repository is public, so that file refers to other documents for people's names instead of repeating them. One rider is in no other event, so that name is in the file.

- Events that aren't in the database are skipped. The lost event is only restored where other documents have its names.
- Older copies of the restored riders that have the id 0 get the rider's id.
- It stops without writing anything if an event is live, if a participation starts at an unexpected time, or if a club or some of the documents that the restored event refers to are missing.
- Running it again changes nothing.

It can't be reversed. Take a backup and dry run it first. The dry run counts the changes:

```bash
MIGRATION_DRY_RUN=1 npm run migrate:up --prefix database
```

## The one session per person and event migration

`20270101120000-one-session-per-person-and-event.js` merges the sessions of the same person and event into one. Two devices that connected at the same moment could each create one, and then only one of them was read. It also adds the unique index on `UserIdentifier` and `EventId` that the app relies on when its first write creates a session.

- The merged session has every sent group. A number that was selected in several has its earliest captured time.
- It refuses to run while an event is live. The merge can't be reversed, and `down` only removes the index.

Dry run it first. The dry run counts the duplicates:

```bash
MIGRATION_DRY_RUN=1 npm run migrate:up --prefix database
```
