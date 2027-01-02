namespace NoTiming.Application.Contracts.Watcher.Models;

/// <summary>A change that is already part of a stored snapshot, and the time it made the person lose sight of, if any.</summary>
public class AppliedSnapshotChangeModel
{
    public string Id { get; set; } = "";
    public string? DiscardedTimestamp { get; set; }
}
