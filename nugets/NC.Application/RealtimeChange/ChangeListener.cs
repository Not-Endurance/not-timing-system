using NC.Application.CRUD.Ports;
using NC.Application.RPC.Changes;
using NC.Application.Retries;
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
    readonly IRead<T> _read;
    readonly TransientRetry _retry;
    readonly KeyedCoalesceInvoker<int> _fetches = new();
    readonly Dictionary<int, long> _localWrites = [];
    long _remoteChanges;

    public ChangeListener(IRead<T> read, TransientRetry retry)
    {
        _read = read;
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

            T? state;
            try
            {
                state = await _retry.Run(() => _read.Read(id));
            }
            catch (Exception)
            {
                // The state we hold may be out of date and nothing else will correct it, so drop it. A local write
                // that landed during the failed read is newer than what we hold, so it stays.
                lock (_gate)
                {
                    if (LocalWritesOf(id) == localWritesBefore)
                    {
                        Store(id, null);
                    }
                }
                throw;
            }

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
