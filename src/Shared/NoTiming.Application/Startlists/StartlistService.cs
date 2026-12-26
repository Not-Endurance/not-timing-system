using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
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
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>
{
    readonly ChangeListener<Participation> _changes;
    readonly INoTimingSocketContext? _socketContext;
    readonly TimeProvider _time;

    public StartlistService(ChangeListener<Participation> changes, TimeProvider time)
        : this(changes, time, null) { }

    public StartlistService(
        ChangeListener<Participation> changes,
        TimeProvider time,
        INoTimingSocketContext? socketContext
    )
    {
        _changes = changes;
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
            Startlist = Empty();
            return false;
        }

        await _changes.Reload();
        Startlist = Build();
        return Startlist.History.Any() || Startlist.Upcoming.Any();
    }

    public Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        Tick();
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        Startlist = Empty();
        ClearState();
        return Task.CompletedTask;
    }

    public void Tick()
    {
        Startlist = Build();
        EmitChanged();
    }

    Startlist Build()
    {
        return new Startlist(new UniqueParticipations(_changes.Cache), _time.GetLocalNow());
    }

    Startlist Empty()
    {
        return new Startlist([], _time.GetLocalNow());
    }
}
