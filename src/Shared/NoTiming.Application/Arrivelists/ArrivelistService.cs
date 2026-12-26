using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Collections;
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
        INotificationHandler<ParticipationChanged>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>
{
    readonly IEventScopedRepository<Participation> _participations;
    readonly INoTimingSocketContext? _socketContext;
    readonly TimeProvider _time;
    UniqueParticipations _state = new();

    public ArrivelistService(IEventScopedRepository<Participation> participations, TimeProvider time)
        : this(participations, time, null) { }

    public ArrivelistService(
        IEventScopedRepository<Participation> participations,
        TimeProvider time,
        INoTimingSocketContext? socketContext
    )
    {
        _participations = participations;
        _time = time;
        _socketContext = socketContext;
    }

    public Arrivelist Arrivelist { get; private set; } = new([], DateTimeOffset.MinValue);
    public IReadOnlyList<ArrivelistEntry> Entries => Arrivelist.Entries;

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext?.Event == null && _socketContext != null)
        {
            _state.Clear();
            Arrivelist = Empty();
            return false;
        }

        var participations = await _participations.ReadMany(x => !x.IsComplete() && !x.IsEliminated());
        _state = new UniqueParticipations(participations);
        Arrivelist = Build();
        return Entries.Any();
    }

    public Task Handle(ParticipationChanged notification, CancellationToken cancellationToken)
    {
        Update(notification.Participation, NCollectionAction.AddOrUpdate);
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _state.Clear();
        Arrivelist = Empty();
        ClearState();
        return Task.CompletedTask;
    }

    public void Tick()
    {
        Arrivelist = Build();
        EmitChanged();
    }

    void Update(Participation participation, NCollectionAction action)
    {
        switch (action)
        {
            case NCollectionAction.AddOrUpdate:
                if (!participation.IsComplete() && !participation.IsEliminated())
                {
                    _state.Upsert(participation);
                }
                else
                {
                    _state.Remove(participation);
                }
                break;
            case NCollectionAction.Remove:
                _state.Remove(participation);
                break;
        }

        Arrivelist = Build();
        EmitChanged();
    }

    Arrivelist Build()
    {
        return new Arrivelist(_state, _time.GetLocalNow());
    }

    Arrivelist Empty()
    {
        return new Arrivelist([], _time.GetLocalNow());
    }
}
