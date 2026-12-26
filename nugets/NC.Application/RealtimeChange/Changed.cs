using NC.Domain.Abstractions;

namespace NC.Application.RealtimeChange;

/// <summary>
/// An aggregate of type <typeparamref name="T"/> changed, whether this client made the change or another client did. The
/// listener for <typeparamref name="T"/> emits it once the cache holds the new state. It carries only the Id: a handler reads
/// the state from the listener's cache, which already holds it when the event is dispatched.
/// </summary>
public sealed record Changed<T> : IDomainEvent
{
    public Changed(int id)
    {
        Id = id;
    }

    public int Id { get; }
}
