namespace NoTiming.Application.Contracts.Core;

/// <summary>What the API did with one sent time.</summary>
public sealed record SnapshotEntryOutcome
{
    public SnapshotEntryOutcome(int number, SnapshotEntryStatus status, string? reason = null)
    {
        Number = number;
        Status = status;
        Reason = reason;
    }

    public int Number { get; }
    public SnapshotEntryStatus Status { get; }

    /// <summary>Why the time was refused, in words for the person who sent it. Null otherwise.</summary>
    public string? Reason { get; }
    public bool IsRefused => Status == SnapshotEntryStatus.Refused;
}
