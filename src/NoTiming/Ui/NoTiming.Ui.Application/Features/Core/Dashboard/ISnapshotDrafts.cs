using NC.Observables;
using NoTiming.Domain.Objects;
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

    /// <summary>
    /// Selects a number, or sets its time. It replaces only the time the person saw, so a time that arrived from another
    /// device meanwhile is not overwritten.
    /// </summary>
    void Save(Snapshot snapshot, Timestamp? seen);

    /// <summary>Removes a number, if its time is still the one in the snapshot the person saw.</summary>
    void Remove(Snapshot seen);

    /// <summary>Moves recorded times to the history of the event they were sent for, also when it isn't shown any more.</summary>
    void MarkSent(int eventId, SnapshotGroup group);

    /// <summary>Leaves the event. Its unsaved changes are still sent.</summary>
    void Clear();
}
