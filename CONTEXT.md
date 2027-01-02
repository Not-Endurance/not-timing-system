# Glossary

The domain terms used in this repo. Architecture and layering conventions are in [docs/architecture.md](docs/architecture.md).

## Applications
Deployable hosts and the capabilities they are built from.
- **NoTiming** - the single AspNetCore shell, deployed as one Azure Web App. It composes **Api**, **EventBus** and **Ui**. Replaces the former **Nexus Warp** server.
- **Api** - the REST capability: host configuration and endpoints.
- **EventBus** - the SignalR capability: host configuration and hubs only. It holds no business logic.
- **Ui** - the Blazor WebAssembly client served by NoTiming. Replaces the former **Witness** web app.
- **Judge** - the MAUI app. Talks to Api over REST and to EventBus over SignalR. Not changed by the rebrand.

## Sign-in
- **Session** - a server-side sign-in. The cookie holds the token; the database holds only its hash.
- **Security stamp** - a value on the user that each session is bound to. Changing it ends every session of the user.
- **Passkey** - a WebAuthn credential registered to a user. It signs the user in without a code.
- **Code challenge** - the pending one-time code for an address. It holds the MAC of the code, never the code, the attempts left and its expiry. There is one per address, and a new request replaces it.
- **Send limit** - the rule that caps code emails: a cooldown per address, and a maximum per address, per IP address and overall in each hour.
- **Proved address** - an email address confirmed by a code. The user's `ProvedAtUtc` is set. Only a proved address is unique.
- **Legacy user** - a user row from before identity, with no proved address. It is adopted in place when a code for its address is verified.
- **Outbox** - the non-production email provider. It stores each message in a collection, so a test can read the code.

## Access
- **User role** - a role on the user row that gives access: Admin, Owner or Manager, highest first. A higher role may do everything a lower one may. A person gives and takes away only the roles below their own, on the user roles page, so nobody changes their own role.
- **Admin** - a user with the `Admin` role. Makes people owners and managers. The role is set only in the database, never through the app.
- **Owner** - a user with the `Owner` role. Makes people managers.
- **Manager** - a user with the `Manager` role. Creates and deletes events, edits the shared registries (athletes, horses, clubs, countries, settings), and operates every event.
- **Event operator** - a user linked as an operator of an event. Operates that event, from its setup to its results, and no other.
- **Staff** - a manager or higher, or an operator of any event. Reads the user directory, and which user an athlete is linked to. Any signed-in user reads the registries and every event setup, without the linked users.

## Vet gate
- **Vet-gate exam** - what the vet found at one gate: heart rates, scores, remarks and a result of Pass or Fail. It is stored on the phase, there is one per phase, with the id of the user who last changed it, and everyone may read it. A Fail eliminates nobody, because that is the judge's decision.
- **Cardiac recovery** - the heart rate after the trot minus the one at the last presentation. Not to be confused with CRI, which here is the compulsory re-inspection time.
- **Veterinary Writer** - an official role that records vet-gate exams and sends no snapshots. Operators, managers, Stewards and the Ground Jury record them too.

## Snapshots and the dashboard
- **Snapshot** - a time that event staff capture for a start number, sent as an arrival or a presentation. Api answers for each one: recorded, already recorded, or refused with the reason.
- **Snapshot drafts** - the numbers a person selected, with the times captured so far. A captured time stays there until it is recorded or the person removes it. Changes are kept in the browser until Api confirms them.
- **Event session** - what a person keeps for one event: their snapshot drafts, the snapshots they sent and their watchlist. There is one per person and event, and each write changes only the part it names. Not to be confused with a sign-in Session.
- **Watchlist** - the participations a signed-in person follows at the top of the Ui's dashboard.

## Track record
- **Track record** - every ride of one athlete or horse in past events, computed from the rankings. Any signed-in user reads it.
- **Track record subject** - the athlete or horse a track record is about. It is told apart by its id, or by its name when an old event stored the id as 0.
- **Ride** - one participation in a track record, with its place in every ranking it counts in.

## Persistence
- **Repository** - a class that reads and writes one collection. Services depend on its interface, so the store behind it can change with minimal change to them. Named `*Repository`, not `*Store`.
- **Document** - the shape of a row as stored in MongoDB. It carries no database attributes; how it is stored is set by a class map in `Stores/MongoDB/Mapping`.
- **Participation reference** - the participation id that a ranking entry or a handout stores in place of the participation. Api fills in the current participation when it reads the document.
