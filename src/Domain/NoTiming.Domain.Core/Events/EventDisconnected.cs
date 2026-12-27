using NC.Domain.Abstractions;

namespace NoTiming.Domain.Core.Events;

/// <summary>
/// The client left an event, or is about to switch to another. A service that holds state for the event clears it by
/// handling this, and loads the new event's state by handling <see cref="EventConnected"/>. A lost connection that
/// recovers does not raise it.
/// </summary>
public record EventDisconnected : IDomainEvent
{
    public EventDisconnected(int? eventId)
    {
        EventId = eventId;
    }

    public int? EventId { get; }
}
