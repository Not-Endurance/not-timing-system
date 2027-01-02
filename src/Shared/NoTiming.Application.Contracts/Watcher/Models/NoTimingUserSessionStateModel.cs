using NC.Application.Authentication.User;
using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Application.Contracts.Shared.Models;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;

namespace NoTiming.Application.Contracts.Watcher.Models;

public class NoTimingUserSessionStateModel
{
    public SnapshotGroupModel[] SnapshotHistory { get; set; } = [];
    public SnapshotModel[] SnapshotSelections { get; set; } = [];
    public int[] WatchedParticipationIds { get; set; } = [];

    public IReadOnlyList<SnapshotGroup> GetSnapshotHistory()
    {
        return SnapshotHistory.Select(x => x.MapToDomain()).ToArray();
    }

    public IReadOnlyList<Snapshot> GetSnapshotSelections()
    {
        return SnapshotSelections.Select(x => x.MapToDomain()).ToArray();
    }

    /// <summary>Applies one change to the selection, by the same rule as the API.</summary>
    public void Save(SnapshotSaveModel change)
    {
        var number = change.Snapshot.Number;
        var stored = SnapshotSelections.FirstOrDefault(x => x.Number == number);
        var result = change.Resolve(stored).Stored;
        SnapshotSelections =
            stored == null
                ? [.. SnapshotSelections, result]
                : SnapshotSelections.Select(x => x.Number == number ? result : x).ToArray();
    }

    public void Remove(SnapshotRemovalModel change)
    {
        SnapshotSelections = SnapshotSelections
            .Where(x => x.Number != change.Number || x.Timestamp != change.Timestamp)
            .ToArray();
    }

    /// <summary>Adds the group to the history unless it is there, and removes its times from the selection.</summary>
    public void AddSent(SentSnapshotsModel change)
    {
        if (SnapshotHistory.Any(x => x.ChangeId == change.Group.ChangeId))
        {
            return;
        }

        SnapshotHistory = [.. SnapshotHistory, change.Group];
        SnapshotSelections = SnapshotSelections
            .Where(x =>
                !change.Group.Entries.Any(sent =>
                    sent.Number == x.Number && (x.Timestamp == null || x.Timestamp == sent.Timestamp)
                )
            )
            .ToArray();
    }

    public NoTimingUserSessionStateModel Copy()
    {
        return new NoTimingUserSessionStateModel
        {
            SnapshotHistory = SnapshotHistory.Select(group => group.Copy()).ToArray(),
            SnapshotSelections = SnapshotSelections.Select(snapshot => snapshot.Copy()).ToArray(),
            WatchedParticipationIds = [.. WatchedParticipationIds],
        };
    }
}
