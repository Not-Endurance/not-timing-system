using System.Collections.Concurrent;
using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.CRUD.Ports;
using NC.Application.RealtimeChange;
using NC.Async.Extensions;
using NC.Exceptions;
using NC.Observables.Structures;
using NC.Safe;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Core.Objects.Documents;
using NoTiming.Judge.Features.Core.State;

namespace NoTiming.Judge.Features.Core.Handouts;

public class HandoutsService
    : NStatefulService<ObservableList<ResultsDocument>>,
        IHandoutsService,
        ICreateHandout,
        ICoreDependentObservables,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>
{
    readonly SemaphoreSlim _semaphore = new(1);
    readonly INoTimingSocketContext _socketContext;
    readonly IEventScopedRepository<Handout> _handoutRepository;
    readonly IRepository<Participation> _participations;
    readonly IEventScopedRepository<Official> _officials;
    readonly ChangeListener<Participation> _changes;
    readonly ConcurrentDictionary<int, int> _completedPhases = [];

    public HandoutsService(
        INoTimingSocketContext socketContext,
        IEventScopedRepository<Handout> handouts,
        IRepository<Participation> participations,
        IEventScopedRepository<Official> officials,
        ChangeListener<Participation> changes
    )
    {
        _socketContext = socketContext;
        _handoutRepository = handouts;
        _participations = participations;
        _officials = officials;
        _changes = changes;
    }

    public IReadOnlyList<ResultsDocument> Documents => State;

    protected override async Task<bool> InitializeState()
    {
        if (!_socketContext.IsConnected)
        {
            return false;
        }

        // Phases completed before now make no handouts. Known numbers are kept, so a phase completed while the
        // connection was lost still makes one on the participation's next change.
        await _changes.Reload();
        foreach (var participation in _changes.Cache)
        {
            _completedPhases.TryAdd(participation.Id, CountCompletedPhases(participation));
        }

        await ReadDocuments();
        return true;
    }

    public Task Reload()
    {
        return ReadDocuments();
    }

    public async Task Delete(IEnumerable<ResultsDocument> documents)
    {
        var documentList = documents.ToList();
        var ids = documentList.Select(x => x.Id).ToHashSet();

        await _semaphore.WaitAsync();
        try
        {
            await _handoutRepository.DeleteMany(x => ids.Contains(x.Id));
            State.RemoveRange(documentList);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<bool> Create(int number)
    {
        var participation = await _participations.Read(x => x.Combination.Number == number);
        GuardHelper.ThrowIfDefault(participation);

        return await CreateIfMissing(participation);
    }

    public async Task<IEnumerable<Combination>> GetCombinations()
    {
        return await SafeHelper.RunWithError(SafeGetCombinations);
    }

    /// <summary>
    /// A completed phase makes a handout, unless the participation already has one or has no phases left. Other changes
    /// make none, so a printed handout does not come back.
    /// </summary>
    public async Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        var participation = _changes.Cache.Find(notification.Id);
        if (participation is null || !HasCompletedPhase(participation))
        {
            return;
        }

        // Participation.IsComplete is false for eliminated participations, which need no handout at the end either.
        if (participation.Phases.All(x => x.IsComplete()))
        {
            return;
        }

        await CreateIfMissing(participation);
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _completedPhases.Clear();
        State.Clear();
        ClearState();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Whether more phases are complete than when this participation was last seen. A change carries only an Id, and the
    /// cache already holds the new state, so the earlier number is kept here.
    /// </summary>
    bool HasCompletedPhase(Participation participation)
    {
        var completed = CountCompletedPhases(participation);
        var previous = _completedPhases.GetValueOrDefault(participation.Id);
        _completedPhases[participation.Id] = completed;
        return completed > previous;
    }

    static int CountCompletedPhases(Participation participation)
    {
        return participation.Phases.Count(x => x.IsComplete());
    }

    async Task<IEnumerable<Combination>> SafeGetCombinations()
    {
        return await _participations.ReadMany().Select(x => x.Combination);
    }

    async Task ReadDocuments()
    {
        var eventInformation = GuardHelper.ThrowIfDefault(_socketContext.Event);

        await _semaphore.WaitAsync();
        try
        {
            var handouts = await _handoutRepository.ReadMany();
            var officials = await _officials.ReadMany();
            State.Replace(handouts.Select(x => new ResultsDocument(x, eventInformation, officials)));
        }
        finally
        {
            _semaphore.Release();
        }
    }

    async Task<bool> CreateIfMissing(Participation participation)
    {
        var eventInformation = GuardHelper.ThrowIfDefault(_socketContext.Event);

        await _semaphore.WaitAsync();
        try
        {
            var existing = await _handoutRepository.Read(x =>
                x.Entries.Any(entry => entry.ParticipationId == participation.Id)
            );
            if (existing != null)
            {
                return false;
            }

            var officials = await _officials.ReadMany();
            var handout = new Handout(participation);
            await _handoutRepository.Create(handout);
            State.AddOrReplace(new ResultsDocument(handout, eventInformation, officials));
            return true;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
