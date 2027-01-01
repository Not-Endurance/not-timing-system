using NC.Application.Authentication.Abstractions;
using NC.Application.HTTP;
using NC.Storage.REST;
using NC.Structures;
using NoTiming.Application.Contracts.Watcher;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Storage.REST;

public class UserSessionApiRepository
    : ApiRepository<NoTimingUserSessionModel, NoTimingUserSessionModel>,
        INoTimingUserSessionRepository,
        INUserSessionRepository<NoTimingUserSessionStateModel>
{
    public UserSessionApiRepository(ApiClient client)
        : base("user-sessions", client) { }

    public new async Task Delete(NoTimingUserSessionModel item)
    {
        await HandleRequest<Result.Empty>(Client.Delete($"{Endpoint}/{item.EventId}/{item.Id}"));
    }

    public async Task<SnapshotSaveResultModel> SaveSnapshot(
        int eventId,
        SnapshotSaveModel change,
        CancellationToken cancellationToken = default
    )
    {
        var endpoint = $"{Endpoint}/{eventId}/snapshots/{change.Snapshot.Number}";
        return (
            await HandleRequest<SnapshotSaveResultModel>(Client.Patch(endpoint, change, cancellationToken))
        )!;
    }

    public Task<SnapshotModel?> RemoveSnapshot(
        int eventId,
        SnapshotRemovalModel change,
        CancellationToken cancellationToken = default
    )
    {
        var endpoint = $"{Endpoint}/{eventId}/snapshots/{change.Number}";
        return HandleRequest<SnapshotModel>(Client.Delete(endpoint, change, cancellationToken));
    }

    public async Task AppendSent(
        int eventId,
        SentSnapshotsModel change,
        CancellationToken cancellationToken = default
    )
    {
        var endpoint = $"{Endpoint}/{eventId}/snapshot-history";
        await HandleRequest<Result.Empty>(Client.Post(endpoint, change, cancellationToken));
    }

    public async Task Watch(string userIdentifier, int eventId, int participationId)
    {
        var endpoint = $"{Endpoint}/{eventId}/watches/{participationId}";
        await HandleRequest<Result.Empty>(Client.Post(endpoint, null));
    }

    public async Task Unwatch(string userIdentifier, int eventId, int participationId)
    {
        var endpoint = $"{Endpoint}/{eventId}/watches/{participationId}";
        await HandleRequest<Result.Empty>(Client.Delete(endpoint));
    }

    public async Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier)
    {
        if (string.IsNullOrWhiteSpace(userIdentifier))
        {
            return null;
        }

        var encodedUserIdentifier = Uri.EscapeDataString(userIdentifier);
        return await HandleRequest<NoTimingUserSessionModel>(
            Client.Get($"{Endpoint}/by-user-identifier/{encodedUserIdentifier}")
        );
    }

    public async Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier, int eventId)
    {
        if (string.IsNullOrWhiteSpace(userIdentifier))
        {
            return null;
        }

        var encodedUserIdentifier = Uri.EscapeDataString(userIdentifier);
        return await HandleRequest<NoTimingUserSessionModel>(
            Client.Get($"{Endpoint}/{eventId}/by-user-identifier/{encodedUserIdentifier}")
        );
    }

    async Task<NoTimingUserSessionStateModel?> INUserSessionRepository<NoTimingUserSessionStateModel>.ReadByUserIdentifier(
        string userIdentifier
    )
    {
        return (await ReadByUserIdentifier(userIdentifier))?.State?.Copy();
    }
}
