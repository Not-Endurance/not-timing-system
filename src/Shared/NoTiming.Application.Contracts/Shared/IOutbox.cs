using NC.Application.RPC.Changes;

namespace NoTiming.Application.Contracts.Shared;

/// <summary>
/// A document whose changes are announced to clients. Each write that should be announced adds a
/// <see cref="PendingNotice"/> to <see cref="PendingNotices"/> in the same update as the change. The event bus takes
/// every pending notice off the document and sends it, so the document itself does not need to know about the bus.
/// </summary>
public interface IOutbox<TEvent>
    where TEvent : ChangeNotice
{
    int Id { get; }

    int EventId { get; }

    /// <summary>Changes not yet announced, oldest first. One entry per write, so two writes are two notices.</summary>
    PendingNotice[] PendingNotices { get; set; }

    TEvent ToEvent(PendingNotice pending);
}

/// <summary>A change waiting to be announced, and the client that made it.</summary>
public class PendingNotice
{
    public string WriterId { get; set; } = string.Empty;
}
