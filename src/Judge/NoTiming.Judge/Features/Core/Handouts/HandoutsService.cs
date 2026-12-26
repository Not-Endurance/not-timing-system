using MediatR;
using NC.Application.Behinds.Adapters;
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
        INotificationHandler<ParticipationChanged>
{
    readonly SemaphoreSlim _semaphore = new(1);
    readonly INoTimingSocketContext _socketContext;
    readonly IEventScopedRepository<Handout> _handoutRepository;
    readonly IEventScopedRepository<Participation> _participations;
    readonly IEventScopedRepository<Official> _officials;

    public HandoutsService(
        INoTimingSocketContext socketContext,
        IEventScopedRepository<Handout> handouts,
        IEventScopedRepository<Participation> participations,
        IEventScopedRepository<Official> officials
    )
    {
        _socketContext = socketContext;
        _handoutRepository = handouts;
        _participations = participations;
        _officials = officials;
    }

    public IReadOnlyList<ResultsDocument> Documents => State;

    protected override async Task<bool> InitializeState()
    {
        if (!_socketContext.IsConnected)
        {
            return false;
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
    public async Task Handle(ParticipationChanged notification, CancellationToken cancellationToken)
    {
        // Participation.IsComplete is false for eliminated participations, which need no handout at the end either.
        if (!notification.HasCompletedPhase || notification.Participation.Phases.All(x => x.IsComplete()))
        {
            return;
        }

        await CreateIfMissing(notification.Participation);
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
