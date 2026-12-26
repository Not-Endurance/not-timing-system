using NC.Application.RPC.Changes;

namespace NC.Application.Outbox;

/// <summary>
/// A document whose changes are announced to clients. Each write that should be announced adds an
/// <see cref="OutboxNotice"/> to <see cref="PendingNotices"/> in the same update as the change. A sender takes every
/// pending notice off the document and sends it to the document's group, so the document does not need to know how
/// notices are sent.
/// </summary>
public interface IOutbox
{
    /// <summary>The connection group the notices go to. A client joins the group it is working in.</summary>
    string GroupId { get; }

    /// <summary>Changes not yet announced, oldest first. One entry per write, so two writes are two notices.</summary>
    OutboxNotice[] PendingNotices { get; set; }

    ChangeNotice ToEvent(OutboxNotice pending);
}

/// <summary>A change waiting to be announced, and the client that made it.</summary>
public class OutboxNotice
{
    public string WriterId { get; set; } = string.Empty;
}
