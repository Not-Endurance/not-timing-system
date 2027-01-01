namespace NoTiming.Application.Contracts.Watcher.Models;

/// <summary>What is stored for a number after a change, and the time that gave way to it if two devices captured it.</summary>
public class SnapshotSaveResultModel
{
    public SnapshotModel Stored { get; set; } = default!;
    public string? DiscardedTimestamp { get; set; }
}
