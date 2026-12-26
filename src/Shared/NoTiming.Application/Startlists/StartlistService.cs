using MediatR;
using NC.Application.Behinds.Adapters;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Contracts.Startlists;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Core.Objects.Startlists;

namespace NoTiming.Application.Startlists;

public class StartlistService
    : NStatefulService,
        IStartUpcoming,
        IStartHistory,
        INotificationHandler<ParticipationChanged>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>
{
    readonly IEventScopedRepository<Participation> _participations;
    readonly INoTimingSocketContext? _socketContext;
    readonly TimeProvider _time;
    UniqueParticipations _state = new();

    public StartlistService(IEventScopedRepository<Participation> participations, TimeProvider time)
        : this(participations, time, null) { }

    public StartlistService(
        IEventScopedRepository<Participation> participations,
        TimeProvider time,
        INoTimingSocketContext? socketContext
    )
    {
        _participations = participations;
        _time = time;
        _socketContext = socketContext;
    }

    public Startlist Startlist { get; private set; } = new([], DateTimeOffset.MinValue);

    public IReadOnlyList<Starter> Upcoming => Startlist.Upcoming;

    public IReadOnlyList<Starter> History => Startlist.History;
    public IReadOnlyDictionary<int, IReadOnlyList<Starter>> HistoryByStage => Startlist.HistoryByStage;

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext?.Event == null && _socketContext != null)
        {
            _state.Clear();
            Startlist = Empty();
            return false;
        }

        var participations = await _participations.ReadMany();
        _state = new UniqueParticipations(participations);
        Startlist = Build();
        return Startlist.History.Any() || Startlist.Upcoming.Any();
    }

    public Task Handle(ParticipationChanged notification, CancellationToken cancellationToken)
    {
        Update(notification.Participation);
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _state.Clear();
        Startlist = Empty();
        ClearState();
        return Task.CompletedTask;
    }

    public void Tick()
    {
        Startlist = Build();
        EmitChanged();
    }

    void Update(Participation participation)
    {
        _state.Upsert(participation);
        Startlist = Build();
        EmitChanged();
    }

    Startlist Build()
    {
        return new Startlist(_state, _time.GetLocalNow());
    }

    Startlist Empty()
    {
        return new Startlist([], _time.GetLocalNow());
    }
}
