using MediatR;
using NC.Application.RealtimeChange;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;

namespace NoTiming.Application.Core;

/// <summary>
/// Empties the participation cache when the connection to an event ends, so no view keeps the old event's participations.
/// Nothing needs clearing on connect, because every consumer reloads the cache when it connects.
/// </summary>
public class ParticipationCacheReset : INotificationHandler<EventDisconnected>
{
    readonly ChangeListener<Participation> _changes;

    public ParticipationCacheReset(ChangeListener<Participation> changes)
    {
        _changes = changes;
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _changes.Reset();
        return Task.CompletedTask;
    }
}
