using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NC.Injection;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;
using NoTiming.Ui.Contracts.Features.Performance;

namespace NoTiming.Ui.Application.Features.Core.Performance;

/// <summary>Every participation in the event, read straight from the realtime cache.</summary>
// TODO: Simplify the participation flow for snapshoting and probably remove this
public class PerformanceParticipations
    : NStatefulService,
        IPerformanceParticipations,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>,
        IScoped
{
    readonly ChangeListener<Participation> _changes;
    readonly INoTimingSocketContext _socketContext;

    public PerformanceParticipations(ChangeListener<Participation> changes, INoTimingSocketContext socketContext)
    {
        _changes = changes;
        _socketContext = socketContext;
    }

    public IReadOnlyList<Participation> Participations => _changes.Cache;

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext.Event == null)
        {
            return false;
        }

        await _changes.Reload();
        return Participations.Any();
    }

    public Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        EmitChanged();
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        ClearState();
        return Task.CompletedTask;
    }
}
