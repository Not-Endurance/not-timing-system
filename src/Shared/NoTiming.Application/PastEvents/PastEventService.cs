using NC.Application.Behinds.Adapters;
using NC.Application.CRUD.Ports;
using NC.Exceptions;
using NC.Krud.Abstractions;
using NC.Krud.Models;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.PastEvents;
using NoTiming.Application.Core;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Objects.Documents;
using NoTiming.Domain.Core.Objects.Startlists;

namespace NoTiming.Application.PastEvents;

public class PastEventService : NStatefulService, IPastEventService, IKrudListBehind<EventInformation>
{
    static readonly IReadOnlyDictionary<int, IReadOnlyList<Starter>> EMPTY_STARTLIST =
        new Dictionary<int, IReadOnlyList<Starter>>();

    readonly IEventInformationRepository _events;
    readonly IUnscopedParticipationRepository _participations;
    readonly IRepository<Ranking> _rankingRepository;
    readonly IRepository<Official> _officialRepository;
    readonly TimeProvider _time;
    readonly List<EventInformation> _pastEvents = [];
    IReadOnlyList<Ranking> _rankings = [];
    IReadOnlyList<Official> _officials = [];
    Startlist? _startlist;
    Ranking? _currentRanking;

    public PastEventService(
        IEventInformationRepository events,
        IUnscopedParticipationRepository participations,
        IRepository<Ranking> rankingRepository,
        IRepository<Official> officialRepository,
        TimeProvider time
    )
    {
        _events = events;
        _participations = participations;
        _rankingRepository = rankingRepository;
        _officialRepository = officialRepository;
        _time = time;
    }

    public IReadOnlyList<EventInformation> Events => _pastEvents.AsReadOnly();
    public EventInformation? Event { get; private set; }
    public int EventId =>
        Event?.Id ?? throw GuardHelper.Exception("Cannot read past-event data before selecting a past event.");
    public IReadOnlyList<Ranking> Rankings => _rankings;
    public Ranking? CurrentRanking => _currentRanking;
    public IReadOnlyDictionary<int, IReadOnlyList<Starter>> StartlistHistoryByStage =>
        _startlist?.HistoryByStage ?? EMPTY_STARTLIST;

    public ResultsDocument? Document => Event == null || CurrentRanking == null ? null : CreateDocument(CurrentRanking);

    protected override async Task<bool> InitializeState()
    {
        var pastEvents = await _events.ReadPast();
        _pastEvents.Clear();
        _pastEvents.AddRange(pastEvents);
        return true;
    }

    public async Task LoadEvent(int eventId)
    {
        await Load();

        if (Event?.Id == eventId && Rankings.Any())
        {
            return;
        }

        Event = _pastEvents.FirstOrDefault(x => x.Id == eventId);
        if (Event == null)
        {
            ClearEventState();
            EmitChanged();
            return;
        }

        var selectedEventId = EventId;
        var participations = await _participations.ReadMany(x => x.EventId == selectedEventId);
        _rankings = (await _rankingRepository.ReadMany(x => x.EventId == selectedEventId)).ToList();
        _officials = (await _officialRepository.ReadMany(x => x.EventId == selectedEventId)).ToList();
        _startlist = new Startlist(participations, _time.GetLocalNow());
        _currentRanking = _rankings.FirstOrDefault();
        EmitChanged();
    }

    public void Select(Ranking ranking)
    {
        _currentRanking = Rankings.FirstOrDefault(x => x.Id == ranking.Id) ?? ranking;
        EmitChanged();
    }

    public ResultsDocument? CreateDocument(Ranking ranking)
    {
        return Event == null ? null : new ResultsDocument(new Result(ranking), Event, _officials);
    }

    public async Task<IEnumerable<EventInformation>> ReadMany()
    {
        await Load();
        return Events;
    }

    public Task Delete(EventInformation entity)
    {
        throw CreateReadOnlyException();
    }

    public Task<KrudDeleteImpact> PreviewDelete(EventInformation entity)
    {
        return Task.FromResult(new KrudDeleteImpact(entity.ToString(), []));
    }

    public Task DeleteCascade(EventInformation entity)
    {
        throw CreateReadOnlyException();
    }

    void ClearEventState()
    {
        _rankings = [];
        _officials = [];
        _startlist = null;
        _currentRanking = null;
    }

    static NotSupportedException CreateReadOnlyException()
    {
        return new NotSupportedException("Past events are read-only.");
    }
}
