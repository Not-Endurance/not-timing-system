using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NoTiming.Application.Contracts.Arrivelists;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Core.Objects.Arrivelists;

namespace NoTiming.Application.Arrivelists;

public class ArrivelistService
    : NStatefulService,
        IArrivelistService,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>
{
    readonly ChangeListener<Participation> _changes;
    readonly INoTimingSocketContext? _socketContext;
    readonly TimeProvider _time;

    public ArrivelistService(ChangeListener<Participation> changes, TimeProvider time)
        : this(changes, time, null) { }

    public ArrivelistService(
        ChangeListener<Participation> changes,
        TimeProvider time,
        INoTimingSocketContext? socketContext
    )
    {
        _changes = changes;
        _time = time;
        _socketContext = socketContext;
    }

    public Arrivelist Arrivelist { get; private set; } = new([], DateTimeOffset.MinValue);
    public IReadOnlyList<ArrivelistEntry> Entries => Arrivelist.Entries;

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext?.Event == null && _socketContext != null)
        {
            Arrivelist = Empty();
            return false;
        }

        await _changes.Reload();
        Arrivelist = Build();
        return Entries.Any();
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
        Arrivelist = Empty();
        ClearState();
        return Task.CompletedTask;
    }

    public void Tick()
    {
        Arrivelist = Build();
        EmitChanged();
    }

    Arrivelist Build()
    {
        var inProgress = _changes.Cache.Where(x => !x.IsComplete() && !x.IsEliminated());
        return new Arrivelist(new UniqueParticipations(inProgress), _time.GetLocalNow());
    }

    Arrivelist Empty()
    {
        return new Arrivelist([], _time.GetLocalNow());
    }
}
