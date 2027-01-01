namespace NoTiming.Application.Contracts.Watcher.Models;

/// <summary>
/// Moves recorded times from a person's snapshot selection to their history. The change id tells a repeat from a new
/// group, so a group reaches the history once even if the answer to the first request was lost.
/// </summary>
public class SentSnapshotsModel
{
    /// <summary>The person who made the change. The API refuses it when someone else is signed in by now.</summary>
    public string UserIdentifier { get; set; } = "";
    public SnapshotGroupModel Group { get; set; } = default!;
}
