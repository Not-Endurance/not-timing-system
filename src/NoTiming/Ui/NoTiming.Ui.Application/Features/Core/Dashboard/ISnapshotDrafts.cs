using NC.Observables;
using NoTiming.Domain.Watcher;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>
/// The numbers the signed-in person selected for a snapshot, with the times captured so far, and the snapshots they sent,
/// for one event. Each change shows at once, is kept in this browser first, and is then sent to the server until the
/// server confirms it. So a captured time survives a lost connection, a page reload and a closed tab, and it stays until
/// it is recorded or the person removes it.
/// </summary>
public interface ISnapshotDrafts : IObservable
{
    IReadOnlyList<Snapshot> Selections { get; }
    IReadOnlyList<SnapshotGroup> History { get; }

    /// <summary>How many of the selected times the server has not confirmed yet.</summary>
    int UnsavedCount { get; }

    /// <summary>
    /// Reads the event's stored list and puts the unsaved changes on top of it, also those an earlier page left in this
    /// browser. It sends them too, so call it again after a reconnect.
    /// </summary>
    Task Load(int eventId);

    /// <summary>Selects a number, or sets its time.</summary>
    void Save(Snapshot snapshot);
    void Remove(Snapshot snapshot);

    /// <summary>Moves recorded times to the history.</summary>
    void MarkSent(SnapshotGroup group);

    /// <summary>Leaves the event. Unsaved changes stay in the browser until the event is loaded again.</summary>
    void Clear();
}
