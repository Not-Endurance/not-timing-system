using Newtonsoft.Json;
using NoTiming.Application.Contracts.Watcher.Models;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>One change to the snapshot drafts that the server has not confirmed. Exactly one of the three kinds is set.</summary>
internal sealed class UnsavedSnapshotChange
{
    /// <summary>Sorts in the order the changes were made, and is unique across devices and tabs.</summary>
    public string Id { get; set; } = default!;
    public int EventId { get; set; }

    /// <summary>Null while the person is not known, because the server has not said who is signed in yet.</summary>
    public string? UserIdentifier { get; set; }
    public SnapshotSaveModel? Save { get; set; }
    public SnapshotRemovalModel? Removal { get; set; }
    public SentSnapshotsModel? Sent { get; set; }

    /// <summary>The server will not take this change. It stays here, and the changes after it are still sent.</summary>
    [JsonIgnore]
    public bool IsRefused { get; set; }

    [JsonIgnore]
    public bool IsInBrowser { get; set; }

    /// <summary>The refused changes that this one corrects. Their copies leave the browser once this one is safe.</summary>
    [JsonIgnore]
    public IReadOnlyList<UnsavedSnapshotChange> Corrected { get; set; } = [];

    public void ApplyTo(NoTimingUserSessionStateModel state)
    {
        if (Save != null)
        {
            state.Save(Save);
        }
        else if (Removal != null)
        {
            state.Remove(Removal);
        }
        else if (Sent != null)
        {
            state.AddSent(Sent);
        }
    }

    public void SetUser(string userIdentifier)
    {
        UserIdentifier = userIdentifier;
        if (Save != null)
        {
            Save.UserIdentifier = userIdentifier;
        }
        else if (Removal != null)
        {
            Removal.UserIdentifier = userIdentifier;
        }
        else if (Sent != null)
        {
            Sent.UserIdentifier = userIdentifier;
        }
    }
}
