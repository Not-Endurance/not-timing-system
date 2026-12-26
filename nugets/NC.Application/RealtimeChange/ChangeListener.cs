using NC.Application.Retries;
using NC.Application.RPC.Changes;
using NC.Async;
using NC.Structures;

namespace NC.Application.RealtimeChange;

/// <summary>
/// Keeps the cache of one aggregate type current. A local write is applied directly, without a read. A notice from
/// another client makes the listener read the aggregate again. A read that started before a local write landed is
/// read again, so an older state never overwrites a newer one. A local write that began before a remote change was
/// applied is not trusted either: the aggregate is read again after it.
/// </summary>
public sealed class ChangeListener<T>
    where T : class, IIdentifiable
{
    readonly object _gate = new();
    readonly Func<int, Task<T?>> _fetch;
    readonly TransientRetry _retry;
    readonly KeyedCoalesceInvoker<int> _fetches = new();
    readonly Dictionary<int, long> _localWrites = [];
    long _remoteChanges;

    /// <param name="fetch">
    /// Reads one aggregate by Id. It must apply whatever scope the client is held to, such as the event, because a read
    /// by Id alone can return another scope's aggregate. It returns null only when the read succeeded and found nothing,
    /// and it throws when the request failed, so the listener can keep the cached state on a failure.
    /// </param>
    public ChangeListener(Func<int, Task<T?>> fetch, TransientRetry retry)
    {
        _fetch = fetch;
        _retry = retry;
    }

    public ChangeCache<T> Cache { get; } = new();

    /// <summary>The Kind that notices for this aggregate type carry.</summary>
    public static string Kind => typeof(T).Name;

    /// <summary>Marks the start of a write. Pass the ticket to <see cref="ApplyWritten"/> or <see cref="ApplyDeleted"/> once the write has succeeded.</summary>
    internal WriteTicket BeginWrite()
    {
        lock (_gate)
        {
            return new WriteTicket(_remoteChanges);
        }
    }

    /// <summary>Applies the state a successful write returned. The Id comes from the state itself.</summary>
    internal Task ApplyWritten(WriteTicket ticket, T state)
    {
        return ApplyLocal(ticket, state.Id, state);
    }

    /// <summary>Applies a successful delete.</summary>
    internal Task ApplyDeleted(WriteTicket ticket, int id)
    {
        return ApplyLocal(ticket, id, null);
    }

    /// <summary>
    /// Stores a state this client has just written, without a read. A fetch that overlaps it reads again, as it does
    /// for a write through the repository.
    /// </summary>
    public Task Apply(T state)
    {
        return ApplyLocal(BeginWrite(), state.Id, state);
    }

    /// <summary>
    /// Runs a write to the server, then applies <paramref name="state"/> to the cache. The write starts after the ticket
    /// is taken, so a remote change that lands during the write makes the listener read the aggregate again.
    /// </summary>
    public async Task TrackUpdate(T state, Func<Task> write)
    {
        var ticket = BeginWrite();
        await write();
        await ApplyWritten(ticket, state);
    }

    /// <summary>
    /// Runs a delete to the server, then removes the Ids from the cache. The Ids are read before the write, so the
    /// caller's enumeration cannot change what is removed.
    /// </summary>
    public async Task TrackDelete(IEnumerable<int> ids, Func<Task> write)
    {
        var deleted = ids.ToList();
        var ticket = BeginWrite();
        await write();
        foreach (var id in deleted)
        {
            await ApplyDeleted(ticket, id);
        }
    }

    /// <summary>
    /// Replaces the cache with a full load, such as the first read after start-up. Cached items missing from the load
    /// are dropped. Each Id counts as a local write, so a fetch that overlaps the load reads again.
    /// </summary>
    public void Replace(IEnumerable<T> states)
    {
        var loaded = states.ToList();
        lock (_gate)
        {
            var loadedIds = loaded.Select(state => state.Id).ToHashSet();
            foreach (var id in Cache.Select(item => item.Id).ToList())
            {
                if (!loadedIds.Contains(id))
                {
                    _localWrites[id] = LocalWritesOf(id) + 1;
                    Store(id, null);
                }
            }

            foreach (var state in loaded)
            {
                _localWrites[state.Id] = LocalWritesOf(state.Id) + 1;
                Store(state.Id, state);
            }
        }
    }

    /// <summary>
    /// Handles a notice. A change from another client is fetched. Our own write is not, because we applied it, unless
    /// the aggregate is not cached yet. That case is how a created aggregate reaches the cache.
    /// </summary>
    public Task Handle(ChangeNotice notice, bool isRemote)
    {
        if (notice.Kind != Kind)
        {
            return Task.CompletedTask;
        }

        var id = notice.Id;
        if (!isRemote && Cache.Contains(id))
        {
            return Task.CompletedTask;
        }
        return _fetches.Invoke(id, () => FetchAndStore(id));
    }

    Task ApplyLocal(WriteTicket ticket, int id, T? state)
    {
        bool refetch;
        lock (_gate)
        {
            _localWrites[id] = LocalWritesOf(id) + 1;
            Store(id, state);
            refetch = _remoteChanges != ticket.RemoteChanges;
        }

        return refetch ? _fetches.Invoke(id, () => FetchAndStore(id)) : Task.CompletedTask;
    }

    async Task FetchAndStore(int id)
    {
        while (true)
        {
            long localWritesBefore;
            lock (_gate)
            {
                localWritesBefore = LocalWritesOf(id);
            }

            // A failed read throws and leaves the cached state as it is. It is not a deletion, and a missing row is
            // worse than a stale one, which the next change for this aggregate corrects.
            var state = await _retry.Run(() => _fetch(id));

            lock (_gate)
            {
                if (LocalWritesOf(id) != localWritesBefore)
                {
                    continue;
                }
                Store(id, state);
                // Every fetched state counts as a remote change, including our own create's. A write in flight
                // then re-reads once more than strictly needed, which is the safe side.
                _remoteChanges++;
                return;
            }
        }
    }

    long LocalWritesOf(int id)
    {
        return _localWrites.GetValueOrDefault(id);
    }

    void Store(int id, T? state)
    {
        if (state is null)
        {
            Cache.Remove(id);
            return;
        }
        Cache.Put(state);
    }
}
