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

    /// <summary>Tells a repeat from a new change.</summary>
    public string ChangeId { get; set; } = "";

    /// <summary>
    /// What is stored after this change. A captured time is never replaced by a selection without one. When two devices
    /// captured the same number, the earlier time is kept and the other is returned as discarded. A change that was
    /// applied before returns the stored snapshot itself.
    /// </summary>
    public SnapshotSaveResultModel Resolve(SnapshotModel? stored)
    {
        if (ChangeId != "" && stored?.AppliedChanges.FirstOrDefault(x => x.Id == ChangeId) is { } applied)
        {
            return new SnapshotSaveResultModel { Stored = stored, DiscardedTimestamp = applied.DiscardedTimestamp };
        }

        var (kept, discarded) = Choose(stored);
        var result = kept.Copy();
        result.AppliedChanges =
        [
            .. stored?.AppliedChanges ?? [],
            new AppliedSnapshotChangeModel { Id = ChangeId, DiscardedTimestamp = discarded },
        ];
        return new SnapshotSaveResultModel { Stored = result, DiscardedTimestamp = discarded };
    }

    (SnapshotModel Kept, string? Discarded) Choose(SnapshotModel? stored)
    {
        if (stored?.Timestamp == null || stored.Timestamp == Snapshot.Timestamp)
        {
            return (Snapshot, null);
        }

        if (Snapshot.Timestamp == null)
        {
            return (stored, null);
        }

        if (stored.Timestamp == ReplacedTimestamp)
        {
            return (Snapshot, null);
        }

        // Times are stored as HH:mm:ss, so the order of the text is the order of the times.
        return string.CompareOrdinal(stored.Timestamp, Snapshot.Timestamp) < 0
            ? (stored, Snapshot.Timestamp)
            : (Snapshot, stored.Timestamp);
    }
}
