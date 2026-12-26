using NC.Application.Outbox;
using NC.Application.RealtimeChange;
using NC.Application.RPC.Changes;

namespace NC.Server.RealtimeChange;

/// <summary>
/// The hubs that notices are sent to. A hub is added when it is mapped, so the emitter never names a hub.
/// </summary>
internal sealed class RealtimeHubs
{
    readonly List<Func<string, string, ChangeNotice, Task>> _senders = [];

    internal void Add(Func<string, string, ChangeNotice, Task> send)
    {
        _senders.Add(send);
    }

    /// <summary>
    /// Sends each pending notice of the document, oldest first, to every hub's group under the procedure for its kind.
    /// Each notice reaches all hubs before the next one starts, so the order of a writer's changes is kept.
    /// </summary>
    internal async Task Deliver(IOutbox document)
    {
        foreach (var pending in document.PendingNotices)
        {
            var notice = document.ToEvent(pending);
            var procedure = RealtimeChangeClient.GetProcedureNameFor(notice.Kind);
            await Task.WhenAll(_senders.Select(send => send(document.GroupId, procedure, notice)));
        }
    }
}
