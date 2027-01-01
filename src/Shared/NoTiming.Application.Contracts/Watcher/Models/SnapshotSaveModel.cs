namespace NoTiming.Application.Contracts.Watcher.Models;

/// <summary>
/// Adds or changes one number in a person's snapshot selection. It names the time it replaces, so a change made on one
/// device can't overwrite a time that another device captured meanwhile.
/// </summary>
public class SnapshotSaveModel
{
    /// <summary>The person who made the change. The API refuses it when someone else is signed in by now.</summary>
    public string UserIdentifier { get; set; } = "";
    public SnapshotModel Snapshot { get; set; } = default!;
    public string? ReplacedTimestamp { get; set; }

    /// <summary>
    /// What is stored after this change. A captured time is never replaced by a selection without one. When two devices
    /// captured the same number, the earlier time is kept and the other is returned as discarded.
    /// </summary>
    public SnapshotSaveResultModel Resolve(SnapshotModel? stored)
    {
        if (stored?.Timestamp == null || stored.Timestamp == Snapshot.Timestamp)
        {
            return new SnapshotSaveResultModel { Stored = Snapshot };
        }

        if (Snapshot.Timestamp == null)
        {
            return new SnapshotSaveResultModel { Stored = stored };
        }

        if (stored.Timestamp == ReplacedTimestamp)
        {
            return new SnapshotSaveResultModel { Stored = Snapshot };
        }

        // Times are stored as HH:mm:ss, so the order of the text is the order of the times.
        return string.CompareOrdinal(stored.Timestamp, Snapshot.Timestamp) < 0
            ? new SnapshotSaveResultModel { Stored = stored, DiscardedTimestamp = Snapshot.Timestamp }
            : new SnapshotSaveResultModel { Stored = Snapshot, DiscardedTimestamp = stored.Timestamp };
    }
}
