using System.Globalization;
using MongoDB.Driver.Linq;
using MongoDB.Driver;
using NC.Application.Authentication.Abstractions;
using NC.Injection;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Application.Contracts.Watcher;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Api.Application.Mongo.Repositories;

/// <summary>
/// The sessions people keep per event. Writes change one part of a session in one update, because several devices of the
/// same person write to it at once. A session's id is its owner's, which repeats across events, so every query names both
/// the owner and the event. A unique index on the two, added by a migration, makes the first write safe to race.
/// </summary>
public class UserSessionMongoRepository
    : MongoRepository<NoTimingUserSessionModel>,
        INoTimingUserSessionRepository,
        INUserSessionRepository<NoTimingUserSessionStateModel>,
        IEventResetRepository,
        ITransient
{
    const string SELECTED_NUMBERS =
        $"{nameof(NoTimingUserSessionModel.State)}.{nameof(NoTimingUserSessionStateModel.SnapshotSelections)}.{nameof(SnapshotModel.Number)}";
    const string HISTORY_CHANGE_IDS =
        $"{nameof(NoTimingUserSessionModel.State)}.{nameof(NoTimingUserSessionStateModel.SnapshotHistory)}.{nameof(SnapshotGroupModel.ChangeId)}";
    static readonly FilterDefinitionBuilder<NoTimingUserSessionModel> FILTER =
        Builders<NoTimingUserSessionModel>.Filter;
    static readonly UpdateDefinitionBuilder<NoTimingUserSessionModel> UPDATE =
        Builders<NoTimingUserSessionModel>.Update;

    readonly ITelemetryService _telemetry;

    public UserSessionMongoRepository(IMongoContext context, ITelemetryService telemetry)
        : base(context, MongoConstants.NTS_DATABASE, MongoConstants.USER_SESSIONS_COLLECTION)
    {
        _telemetry = telemetry;
    }

    protected override UpdateDefinition<NoTimingUserSessionModel> GetUpdateDefinition(NoTimingUserSessionModel document)
    {
        throw new NotSupportedException("A session is changed one part at a time, so that devices don't overwrite it.");
    }

    protected override System.Linq.Expressions.Expression<Func<NoTimingUserSessionModel, bool>> GetItemFilter(
        NoTimingUserSessionModel item
    )
    {
        return x => x.Id == item.Id && x.EventId == item.EventId;
    }

    public async Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier)
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(ReadByUserIdentifier));

        if (string.IsNullOrWhiteSpace(userIdentifier))
        {
            return null;
        }

        return await GetCollection().Find(x => x.UserIdentifier == userIdentifier).FirstOrDefaultAsync();
    }

    public async Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier, int eventId)
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(ReadByUserIdentifier));

        if (string.IsNullOrWhiteSpace(userIdentifier))
        {
            return null;
        }

        return await GetCollection()
            .Find(x => x.UserIdentifier == userIdentifier && x.EventId == eventId)
            .FirstOrDefaultAsync();
    }

    public async Task<SnapshotSaveResultModel> SaveSnapshot(
        int eventId,
        SnapshotSaveModel change,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(SaveSnapshot));
        var number = change.Snapshot.Number;

        // Each write applies only if the number is still as it was read. Otherwise another device got in between, and the
        // change is resolved again with what that device stored.
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = await ReadByUserIdentifier(change.UserIdentifier, eventId);
            var stored = session?.State?.SnapshotSelections.FirstOrDefault(x => x.Number == number);
            var result = change.Resolve(stored);
            if (stored == null)
            {
                var isMissing = FILTER.Ne(SELECTED_NUMBERS, number);
                var add = UPDATE.Push(x => x.State!.SnapshotSelections, result.Stored);
                if (await TryUpsert(change.UserIdentifier, eventId, isMissing, add))
                {
                    return result;
                }

                continue;
            }

            if (stored.Timestamp == result.Stored.Timestamp)
            {
                return result;
            }

            var isUnchanged = FILTER.ElemMatch(
                x => x.State!.SnapshotSelections,
                x => x.Number == number && x.Timestamp == stored.Timestamp
            );
            var replaced = await GetCollection()
                .UpdateOneAsync(
                    IsSession(change.UserIdentifier, eventId) & isUnchanged,
                    UPDATE.Set(x => x.State!.SnapshotSelections.FirstMatchingElement(), result.Stored),
                    cancellationToken: cancellationToken
                );
            if (replaced.MatchedCount > 0)
            {
                return result;
            }
        }
    }

    public async Task<SnapshotModel?> RemoveSnapshot(
        int eventId,
        SnapshotRemovalModel change,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(RemoveSnapshot));

        var session = await GetCollection()
            .FindOneAndUpdateAsync<NoTimingUserSessionModel>(
                IsSession(change.UserIdentifier, eventId),
                UPDATE.PullFilter(
                    x => x.State!.SnapshotSelections,
                    x => x.Number == change.Number && x.Timestamp == change.Timestamp
                ),
                new() { ReturnDocument = ReturnDocument.After },
                cancellationToken
            );
        return session?.State?.SnapshotSelections.FirstOrDefault(x => x.Number == change.Number);
    }

    public async Task AppendSent(
        int eventId,
        SentSnapshotsModel change,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(AppendSent));

        // Only the times that were sent leave the selection. A different time for the same number is another device's.
        var sent = Builders<SnapshotModel>.Filter.Or(
            change.Group.Entries.Select(entry =>
                Builders<SnapshotModel>.Filter.Eq(x => x.Number, entry.Number)
                & Builders<SnapshotModel>.Filter.In(x => x.Timestamp, [null, entry.Timestamp])
            )
        );
        var isNew = FILTER.Ne(HISTORY_CHANGE_IDS, change.Group.ChangeId);
        var move = UPDATE
            .Push(x => x.State!.SnapshotHistory, change.Group)
            .PullFilter(x => x.State!.SnapshotSelections, sent);

        while (!await TryUpsert(change.UserIdentifier, eventId, isNew, move))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = await ReadByUserIdentifier(change.UserIdentifier, eventId);
            if (session?.State?.SnapshotHistory.Any(x => x.ChangeId == change.Group.ChangeId) == true)
            {
                return;
            }
        }
    }

    public async Task Watch(string userIdentifier, int eventId, int participationId)
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(Watch));

        // It fails only when another request created the session at the same moment, and then the update finds it.
        var watch = UPDATE.AddToSet(x => x.State!.WatchedParticipationIds, participationId);
        while (!await TryUpsert(userIdentifier, eventId, FILTER.Empty, watch)) { }
    }

    public async Task Unwatch(string userIdentifier, int eventId, int participationId)
    {
        using var activity = _telemetry.StartActivity(nameof(UserSessionMongoRepository), nameof(Unwatch));

        await GetCollection()
            .UpdateOneAsync(
                IsSession(userIdentifier, eventId),
                UPDATE.Pull(x => x.State!.WatchedParticipationIds, participationId)
            );
    }

    public Task DeleteAllForEvent(int eventId)
    {
        return DeleteMany(x => x.EventId == eventId);
    }

    async Task<NoTimingUserSessionStateModel?> INUserSessionRepository<NoTimingUserSessionStateModel>.ReadByUserIdentifier(
        string userIdentifier
    )
    {
        return (await ReadByUserIdentifier(userIdentifier))?.State?.Copy();
    }

    static FilterDefinition<NoTimingUserSessionModel> IsSession(string userIdentifier, int eventId)
    {
        return FILTER.Eq(x => x.UserIdentifier, userIdentifier) & FILTER.Eq(x => x.EventId, eventId);
    }

    /// <summary>
    /// Updates the session if it meets the condition, and creates it if the person has none for the event. Returns false
    /// when there is a session that doesn't meet the condition.
    /// </summary>
    async Task<bool> TryUpsert(
        string userIdentifier,
        int eventId,
        FilterDefinition<NoTimingUserSessionModel> condition,
        UpdateDefinition<NoTimingUserSessionModel> update
    )
    {
        try
        {
            await GetCollection()
                .UpdateOneAsync(
                    IsSession(userIdentifier, eventId) & condition,
                    update
                        .SetOnInsert(x => x.Id, int.Parse(userIdentifier, CultureInfo.InvariantCulture))
                        .SetOnInsert(x => x.TenantId, new NoTimingUserSessionModel().TenantId),
                    new UpdateOptions { IsUpsert = true }
                );
            return true;
        }
        catch (MongoWriteException exception)
            when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }
}
