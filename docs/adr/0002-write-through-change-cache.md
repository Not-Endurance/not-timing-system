# Write-through change cache with pending notices

Clients keep a cache of each aggregate type and apply their own writes to it directly, through a repository that wraps the server repository. Reads stay plain queries and never touch the cache. Remote changes arrive as notices that carry only the aggregate Id, its kind and the writer, and the listener fetches the state. On the server, each announced write adds a `PendingNotice` to the document's `PendingNotices` array in the same update as the change, and the poller takes the whole array in one atomic step before it publishes. We chose the array over a single `Emitted` marker because a marker keeps only the last writer: two writes before a tick become one notice carrying the second writer, so the second writer's client ignores it and never learns of the first change.

Decided tradeoffs, accepted:
- The write ports report a rejected update or delete only through logging, so the cache applies it anyway. The rejected value stays until that aggregate changes again or the client reloads.
- A created aggregate is not applied from the write, because the port does not return its Id, so the caller's object keeps no Id.
- Event setup does not announce participation creates. A participation created during setup reaches a client's cache on reload, not through a notice. Announcing creates would close this, and we chose not to.
- A notice lost to a failed publish, or to a client that is disconnected when it is sent, is not replayed. The Judge loads its cache on start-up. Reload on reconnect is the planned recovery and is not built yet, so a client that reconnects can keep a stale state until that aggregate changes again.
- A remote change whose read fails keeps the cached state, after the retries run out. Only a read that succeeds and finds nothing removes it. The change listener reads through the client, not the repository, because the repository turns a failed request into "no such aggregate". A stale row is accepted over a missing one; the next change for that aggregate corrects it.

Rejected: changing the write ports to return the stored aggregate. It would close the first two gaps directly, but every repository implementation would change for a rare failure.
