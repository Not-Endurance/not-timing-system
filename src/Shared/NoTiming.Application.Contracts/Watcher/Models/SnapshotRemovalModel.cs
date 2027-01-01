namespace NoTiming.Application.Contracts.Watcher.Models;

/// <summary>
/// Removes one number from a person's snapshot selection, but only if its time is still the one the person saw. A time
/// that another device captured meanwhile stays.
/// </summary>
public class SnapshotRemovalModel
{
    /// <summary>The person who made the change. The API refuses it when someone else is signed in by now.</summary>
    public string UserIdentifier { get; set; } = "";
    public int Number { get; set; }
    public string? Timestamp { get; set; }
}
