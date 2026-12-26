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
using NoTiming.Domain.Core.Objects.Documents;
using NoTiming.Domain.Objects;
using NoTiming.Judge.Features.Core.State;

namespace NoTiming.Judge.Features.Core.Handouts;

public class HandoutsService
    : NStatefulService<ObservableList<ResultsDocument>>,
        IHandoutsService,
        ICreateHandout,
        ICoreDependentObservables,
        INotificationHandler<Changed<Participation>>
{
    readonly SemaphoreSlim _semaphore = new(1);
    readonly INoTimingSocketContext _socketContext;
    readonly IEventScopedRepository<Handout> _handoutRepository;
    readonly IRepository<Participation> _participations;
    readonly IEventScopedRepository<Official> _officials;
    readonly ChangeCache<Participation> _changes;
    readonly TimeProvider _time;

    public HandoutsService(
        INoTimingSocketContext socketContext,
        IEventScopedRepository<Handout> handouts,
        IRepository<Participation> participations,
        IEventScopedRepository<Official> officials,
        ChangeCache<Participation> changes,
        TimeProvider time
    )
    {
        _socketContext = socketContext;
        _handoutRepository = handouts;
        _participations = participations;
        _officials = officials;
        _changes = changes;
        _time = time;
    }

    public IReadOnlyList<ResultsDocument> Documents => State;

    protected override async Task<bool> InitializeState()
    {
        if (!_socketContext.IsConnected)
        {
            return false;
        }
        var handouts = await _handoutRepository.ReadMany();
        var officials = await _officials.ReadMany();
        if (State.Count != 0)
        {
            return true;
        }
        var documents = handouts.Select(handout => new ResultsDocument(handout, _socketContext.Event, officials));
        State.Replace(documents);
        return true;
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

    public async Task Create(int number)
    {
        var participation = await _participations.Read(x => x.Combination.Number == number);
        GuardHelper.ThrowIfDefault(participation);

        await CreateDocument(participation);
    }

    public async Task<IEnumerable<Combination>> GetCombinations()
    {
        return await SafeHelper.RunWithError(SafeGetCombinations);
    }

    /// <summary>
    /// A handout is made for a participation whose last started phase is complete and not the final phase. A handout
    /// already made for the participation is replaced, so each participation has one handout. A notice carries only the Id
    /// and can repeat for the same state, so a handout already made from the same phase times is kept.
    /// </summary>
    public async Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        var participation = _changes.Find(notification.Id);
        if (participation is null || !participation.IsHandoutDue(_time.GetUtcNow()))
        {
            return;
        }

        await CreateDocument(participation, skipIfCurrent: true);
    }

    async Task<IEnumerable<Combination>> SafeGetCombinations()
    {
        return await _participations.ReadMany().Select(x => x.Combination);
    }

    async Task CreateDocument(Participation participation, bool skipIfCurrent = false)
    {
        var eventInformation = GuardHelper.ThrowIfDefault(_socketContext.Event);
        var officials = await _officials.ReadMany();

        var handout = new Handout(participation);
        var document = new ResultsDocument(handout, eventInformation, officials);

        await _semaphore.WaitAsync();
        try
        {
            if (skipIfCurrent && HasHandoutFromSamePhases(participation))
            {
                return;
            }

            await _handoutRepository.DeleteMany(x => x.Entries.Any(entry => entry.ParticipationId == participation.Id));
            var existingDocuments = State
                .Where(x => x.Entries.Any(entry => entry.ParticipationId == participation.Id))
                .ToList();
            if (existingDocuments.Count != 0)
            {
                State.RemoveRange(existingDocuments);
            }
            await _handoutRepository.Create(handout);
            State.AddOrReplace(document);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // Only one handout is held per participation, so it is the one to compare with. Its phase times are the state it was
    // made from.
    bool HasHandoutFromSamePhases(Participation participation)
    {
        var made = State.Where(x => x.Entries.Any(entry => entry.ParticipationId == participation.Id)).ToList();
        if (made.Count != 1)
        {
            return false;
        }

        var madeFrom = made[0].Entries.Single(entry => entry.ParticipationId == participation.Id).Participation;
        return PhaseTimes(madeFrom).SequenceEqual(PhaseTimes(participation));
    }

    static List<(Timestamp? Arrive, Timestamp? Present, Timestamp? Represent)> PhaseTimes(Participation participation)
    {
        return participation
            .Phases.Select(phase => (phase.ArriveTime, phase.PresentTime, phase.RepresentTime))
            .ToList();
    }
}
