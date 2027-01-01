namespace NoTiming.Application.Contracts.Core;

public enum SnapshotEntryStatus
{
    Recorded = 1,

    /// <summary>The same time was stored before, as when a snapshot is sent again because its answer was lost.</summary>
    AlreadyRecorded = 2,
    Refused = 3,
}
