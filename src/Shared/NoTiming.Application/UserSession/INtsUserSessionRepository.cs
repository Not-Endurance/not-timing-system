using NC.Application.Authentication.Abstractions;
using NoTiming.Application.Contracts.Watcher.Models;

namespace NoTiming.Application.UserSession;

/// <summary>
/// What a person keeps for one event: the numbers they selected for a snapshot, with the times captured so far, and the
/// snapshots they sent, and the participations they watch. Each write changes only the part it names, and the first one creates the session, so devices of
/// the same person never overwrite each other.
/// </summary>
public interface INoTimingUserSessionRepository : INUserSessionRepository<NoTimingUserSessionModel>
{
    Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier, int eventId);
    Task<SnapshotSaveResultModel> SaveSnapshot(
        int eventId,
        SnapshotSaveModel change,
        CancellationToken cancellationToken = default
    );

    /// <summary>Returns what is still stored for the number, when another device captured a time for it meanwhile.</summary>
    Task<SnapshotModel?> RemoveSnapshot(
        int eventId,
        SnapshotRemovalModel change,
        CancellationToken cancellationToken = default
    );
    Task AppendSent(int eventId, SentSnapshotsModel change, CancellationToken cancellationToken = default);

    /// <summary>Adds a participation of the event to the ones the person watches. The API takes the person from the sign-in.</summary>
    Task Watch(string userIdentifier, int eventId, int participationId);
    Task Unwatch(string userIdentifier, int eventId, int participationId);
    Task Delete(NoTimingUserSessionModel item);
}
