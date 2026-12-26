using NC.Application.CRUD.Ports;
using NC.Application.DomainEvents;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using NC.Async;
using NC.Structures;

namespace NC.Application.RealtimeChange;

/// <summary>
/// Keeps the cache of one aggregate type current, and emits <see cref="Changed{T}"/> for each state it stores. A write made
/// through a repository stores the state it returned, without a read, and the notice that write sends is skipped. A notice
/// from another client reads the aggregate. A read that started before a local write landed is read again, so an older state
/// never overwrites a newer one. A local write that began before a remote change was applied is not trusted either: the
/// aggregate is read again after it. A write that got no answer may still have been stored, so the aggregate is read again
/// after it. A deletion has no state to emit, and a full load is the starting state rather than a change, so neither emits.
/// </summary>
public sealed class ChangeListener<T>
    where T : class, IIdentifiable
{
    readonly object _gate = new();
    readonly Func<int, Task<T?>> _fetch;
    readonly TransientRetry _retry;
    readonly Func<Task<IEnumerable<T>>>? _loadAll;
    readonly IDomainEventDispatcher? _events;
    readonly KeyedCoalesceInvoker<int> _fetches = new();
    readonly Dictionary<int, long> _localWrites = [];
    long _remoteChanges;
    long _version;
    int _generation;
    Task? _reload;

    /// <param name="fetch">
    /// Reads one aggregate by Id. It must apply whatever scope the client is held to, such as the event, because a read
    /// by Id alone can return another scope's aggregate. It returns null only when the read succeeded and found nothing,
    /// and it throws when the request failed, so the listener can keep the cached state on a failure.
    /// </param>
    /// <param name="retry">Retries a failed read.</param>
    /// <param name="loadAll">
    /// Reads every aggregate in the scope, for <see cref="Reload"/>. It follows the same scope rule as <paramref name="fetch"/>.
    /// Without it, <see cref="Reload"/> does nothing and the cache fills only from notices and local writes.
    /// </param>
    /// <param name="events">
    /// Dispatches <see cref="Changed{T}"/> for each state the listener stores, once the cache holds it. Without it the
    /// listener stores states silently.
    /// </param>
    public ChangeListener(
        Func<int, Task<T?>> fetch,
        TransientRetry retry,
        Func<Task<IEnumerable<T>>>? loadAll = null,
        IDomainEventDispatcher? events = null
    )
    {
        _fetch = fetch;
        _retry = retry;
        _loadAll = loadAll;
        _events = events;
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
    /// Stores a state this client has just written, without a read, and emits its change. A fetch that overlaps it reads
    /// again, as it does for a write through the repository.
    /// </summary>
    public Task Apply(T state)
    {
        return ApplyLocal(BeginWrite(), state.Id, state);
    }

    /// <summary>
    /// Runs a write to the server, then applies <paramref name="state"/> to the cache. If the write is refused, the cache is
    /// left unchanged: a refused write is not stored, and it sends no notice that would correct the cache later, as ADR
    /// 0002 records. If it got no answer, the aggregate is read again. The write starts after the ticket is taken, so a
    /// remote change that lands during the write makes the listener read the aggregate again.
    /// </summary>
    public async Task TrackUpdate(T state, Func<Task> write)
    {
        var ticket = BeginWrite();
        try
        {
            await write();
        }
        catch (StoreException)
        {
            await ReadAfterUnknownOutcome([state.Id]);
            throw;
        }

        await ApplyWritten(ticket, state);
    }

    /// <summary>
    /// Runs a delete to the server, then removes the Ids from the cache. A refused delete leaves the cache unchanged, and a
    /// delete that got no answer is read again, as <see cref="TrackUpdate"/> does. The Ids are read before the write, so the
    /// caller's enumeration cannot change what is removed.
    /// </summary>
    public async Task TrackDelete(IEnumerable<int> ids, Func<Task> write)
    {
        var deleted = ids.ToList();
        var ticket = BeginWrite();
        try
        {
            await write();
        }
        catch (StoreException)
        {
            await ReadAfterUnknownOutcome(deleted);
            throw;
        }

        foreach (var id in deleted)
        {
            await ApplyDeleted(ticket, id);
        }
    }

    /// <summary>
    /// Runs a write that returns the aggregates it changed, such as a command or a batch of snapshots, then stores each of
    /// them and emits its change. The write must return every aggregate it changed. A write that got no answer reloads the
    /// scope, since it may have changed any of them.
    /// </summary>
    public async Task<TResult> TrackWrite<TResult>(Func<Task<TResult>> write, Func<TResult, IEnumerable<T>> changed)
    {
        var ticket = BeginWrite();
        TResult result;
        try
        {
            result = await write();
        }
        catch (StoreException)
        {
            await ReloadAfterUnknownOutcome();
            throw;
        }

        var states = changed(result).ToList();

        // Every state is stored before any is emitted, so a handler that throws cannot leave the cache behind the write.
        var readAgain = new List<int>();
        foreach (var state in states)
        {
            if (StoreLocal(ticket, state.Id, state))
            {
                readAgain.Add(state.Id);
            }
        }

        foreach (var state in states)
        {
            await Emit(state);
        }

        foreach (var id in readAgain)
        {
            await ReadAgain(id);
        }

        return result;
    }

    /// <summary>
    /// Replaces the cache with a full load, such as the first read after start-up. Cached items missing from the load
    /// are dropped. Each Id counts as a local write, so a fetch that overlaps the load reads again. Nothing is emitted,
    /// since a load is the starting state.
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
    /// Loads every aggregate in the scope into the cache. A reload that is already running is shared, so consumers that
    /// reload on the same connect make one read. A load that a change overtakes reads again.
    /// </summary>
    public Task Reload()
    {
        if (_loadAll is null)
        {
            return Task.CompletedTask;
        }

        lock (_gate)
        {
            if (_reload is { IsCompleted: false } running)
            {
                return running;
            }

            _reload = LoadAll(_generation);
            return _reload;
        }
    }

    /// <summary>
    /// Empties the cache and discards a reload still running. Used when the connection to the event ends.
    /// </summary>
    public void Reset()
    {
        lock (_gate)
        {
            _generation++;
            _reload = null;
        }

        Replace(Array.Empty<T>());
    }

    /// <summary>
    /// Handles a notice. A notice from another client reads the aggregate and emits its change. Our own notice for a
    /// cached aggregate is skipped: the write that sent it stored and emitted the state it returned, as every write
    /// through a repository does (ADR 0002). Our own notice for an aggregate not in the cache is read.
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

    // The outcome of a write that got no answer is unknown, and the notice of a write that was stored is skipped for a
    // cached aggregate. So the aggregates the write may have changed are read now. A failed read keeps the cached state,
    // and the write's own failure is raised by the caller.
    async Task ReadAfterUnknownOutcome(IEnumerable<int> ids)
    {
        foreach (var id in ids)
        {
            try
            {
                await _fetches.Invoke(id, () => FetchAndStore(id));
            }
            catch (RepositoryException)
            {
                // The read failed too. The next notice for this aggregate corrects the cache.
            }
        }
    }

    async Task ReloadAfterUnknownOutcome()
    {
        try
        {
            await Reload();
        }
        catch (RepositoryException)
        {
            // As above: the cache keeps its state until the next notice or reload.
        }
    }

    async Task ApplyLocal(WriteTicket ticket, int id, T? state)
    {
        var readAgain = StoreLocal(ticket, id, state);
        await Emit(state);
        if (readAgain)
        {
            await ReadAgain(id);
        }
    }

    // Stores a state a write returned. Reports whether a remote change landed during the write, so the aggregate must be
    // read again.
    bool StoreLocal(WriteTicket ticket, int id, T? state)
    {
        lock (_gate)
        {
            _localWrites[id] = LocalWritesOf(id) + 1;
            Store(id, state);
            return _remoteChanges != ticket.RemoteChanges;
        }
    }

    // A remote change landed during a write, so the state the write stored may be older than the aggregate.
    Task ReadAgain(int id)
    {
        return _fetches.Invoke(id, () => FetchAndStore(id));
    }

    // Emits the change for a stored state. A deletion has no state, so nothing is emitted for it.
    async Task Emit(T? state)
    {
        if (state is null || _events is null)
        {
            return;
        }

        await _events.Dispatch(new Changed<T>(state.Id));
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
            }

            await Emit(state);
            return;
        }
    }

    async Task LoadAll(int generation)
    {
        while (true)
        {
            long versionBefore;
            lock (_gate)
            {
                versionBefore = _version;
            }

            // A failed read throws and leaves the cache as it is. The next Reload reads again.
            var states = (await _retry.Run(() => _loadAll!())).ToList();

            lock (_gate)
            {
                if (generation != _generation)
                {
                    return;
                }

                // The cache changed while loading, so this snapshot may be older than what is cached. Read again.
                if (versionBefore != _version)
                {
                    continue;
                }

                Replace(states);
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
        _version++;
        if (state is null)
        {
            Cache.Remove(id);
            return;
        }
        Cache.Put(state);
    }
}
