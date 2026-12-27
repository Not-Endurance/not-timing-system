# Realtime change

Realtime change is the one framework through which clients and the server exchange changes to an aggregate. It works in two directions:

- **Client to server, over REST.** A client sends every write to the API through the aggregate's repository. The API applies it and returns the new state.
- **Server to client, over SignalR.** The server tells the other clients in the event that an aggregate changed. The notice carries no state: a client that receives it reads the aggregate over REST.

SignalR never carries a write or an aggregate's state, so the API stays the one place where rules run and state is read. The framework lives in `NC.Application/RealtimeChange` for clients and `NC.Server/RealtimeChange` for the server, and it knows nothing about timing. Features don't talk to the socket. They write through a repository, read from a cache and react to one event.

## How a change travels

1. A client writes through the repository. The repository stores the state the API returned in the client's `ChangeCache<T>`, through `ChangeListener<T>`.
2. The listener emits `Changed<T>` on that client, and its services react.
3. In the same database update as the change, the API adds an `OutboxNotice` with the writer to the document's `PendingNotices`.
4. `RealtimeChangeEmitter<TDocument>` takes the pending notices and sends each as a `ChangeNotice` to the event's group on every mapped hub.
5. The writer's client skips its own notice. Every other client reads the aggregate, stores it in its cache and emits the same `Changed<T>`.

## Using it

- **Client:** `AddRealtimeChange<T>()` registers the listener, its cache and the notice procedure. The repository for the type takes the listener. A service handles `Changed<T>` and reads the state from the cache.
- **Server:** the document implements `IOutbox`, its announced writes add an `OutboxNotice`, `AddRealtimeChangeEmitter<TDocument>` starts the emitter, and `MapRealtimeHub<THub>` maps each hub that should send notices.

Participations are the only aggregate that uses it today.

## Decisions

**The cache is written through.** A client's repository takes the type's change listener when one is registered, and applies its updates, deletes, commands and batch writes to the cache. Every write to the aggregate must go through that repository, and a response must return every aggregate the write changed. That is why a client can skip its own notice for a cached aggregate. A write that bypasses the repository leaves the cache stale. Without a listener the repository only sends requests. Reads stay plain queries and never touch the cache.

**Notices wait in the document.** The notice is stored in the same update as the change, and the emitter takes the whole array in one atomic step before it sends. We chose an array over a single `Emitted` marker because a marker keeps only the last writer: two writes before a tick become one notice carrying the second writer, so the second writer's client ignores it and never learns of the first change.

**There is one notice connection.** One `RealtimeChangeClient` receives every notice, runs them one at a time, and hands each to its type's listener. `RealtimeChangeClient.GetProcedureNameFor<T>()` names the procedure for both ends, and the server sends through an untyped hub, so no typed hub contract is needed. Hubs are mapped explicitly, not found by scanning assemblies. `RpcClient` stays a general bi-directional SignalR utility that the realtime client builds on.

**`Changed<T>` is a pointer into the cache.** The listener emits it once the cache holds the state, through the same dispatcher as every other domain event. It carries only the Id, and it is the same whether this client or another made the change, so no handler checks where a change came from. Consumers hold no copy of the aggregates: a view reads the cache and only emits on a change.

**Connecting loads, disconnecting clears.** `EventConnected` and `EventDisconnected` are the only signals for this. A service that needs the event's aggregates calls `Reload` when it handles `EventConnected`. A service that holds anything for the event clears it when it handles `EventDisconnected`, and `ParticipationCacheReset` empties the cache the same way. Switching events disconnects from the old one first. An automatic reconnect raises `EventConnected` without `EventDisconnected`, so every connect reloads rather than trusting the cache.

## Accepted tradeoffs

- A rejected update or delete leaves the cache unchanged. The server did not accept it and sends no notice for it, so a stored attempt would never be corrected. A write that gets no answer may still have been stored, and the notice of a stored write is skipped for a cached aggregate, so the listener reads the aggregate again. A batch write reloads the scope, since it does not know which aggregates it changed.
- A created aggregate is not applied from the write, because the port does not return its Id, so the caller's object keeps no Id.
- Event setup does not announce participation creates. A participation created during setup reaches a client's cache on reload, not through a notice. Announcing creates would close this, and we chose not to.
- A lost notice is not replayed. A client that was disconnected catches up when it reloads on reconnect. A client that stayed connected while a publish failed keeps a stale state until that aggregate changes again or the client reloads.
- A remote change whose read fails keeps the cached state, after the retries run out. Only a read that succeeds and finds nothing removes it. The change listener reads through the repository, which throws a `RepositoryException` on a failed request and returns null only for a 404, so a failed read is never taken as a missing row. A stale row is accepted over a missing one; the next change for that aggregate corrects it.
- A deletion emits nothing, because it leaves no state to point at. A full load emits nothing either, because it is the starting state rather than a change. A write's change is emitted when the write stores it. A notice that reaches the client before the write's answer is skipped for a cached aggregate, so the change is emitted once, from the write.

## Rejected

- **Changing the write ports to return the stored aggregate.** It would close the first two gaps directly, but every repository implementation would change for a rare failure.
- **A decorator that wraps the repository and is registered in its place.** DI resolves by service type, so the decorator's inner repository would be the decorator itself unless the inner one is registered separately under a key or type. Making the cache an optional dependency of the repository avoids a second registration and keeps the wiring in the repository's constructor.
- **Reading every own notice, so that a write which bypasses the repository is still corrected.** It costs a read for every write, and it hides the bypass rather than fixing it: the bypassing write is the defect. Every write now goes through the repository, so the skip is safe.
- **A per-application observer that dropped local changes and relied on the notice.** A notice that reached the client before its write's answer was skipped, so the observer was given the state from before the write and was never told the written state. Emitting each stored change from the listener closes that window for every write that goes through the repository.
- **A separate observer interface beside the listener, with one observer class per type.** The listener already holds the state at the moment it stores it, so an observer would only repeat that path. A domain event carries the same information through the dispatcher every service already uses.
- **An `isRemote` flag on `Changed<T>`.** The recently-changed highlight applies to local and remote changes alike, so nothing downstream needs to know where a change came from. The flag still decides the own-notice skip in the listener, which is where it belongs.
- **An interface for cleanup on disconnect, injected as a list and called by one service.** The Judge had one beside `EventDisconnected`, and a service could be covered by one and missed by the other. The selected participation of the old event stayed selected that way.
