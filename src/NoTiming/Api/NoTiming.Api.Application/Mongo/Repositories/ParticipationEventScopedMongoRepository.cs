using System.Diagnostics;
using MongoDB.Driver;
using NC.Application.Outbox;
using NC.Server.ClientIdentity;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Features.Participations;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Shared;

namespace NoTiming.Api.Application.Mongo.Repositories;

public class ParticipationEventScopedMongoRepository
    : EventScopedMongoRepository<ParticipationModel>,
        IParticipationChangeRepository
{
    readonly IRequestClientIdentity _clientIdentity;
    readonly ITelemetryService _telemetry;

    public ParticipationEventScopedMongoRepository(
        IMongoContext context,
        ITelemetryService telemetry,
        IRequestClientIdentity clientIdentity
    )
        : base(context, MongoConstants.NTS_DATABASE, MongoConstants.PARTICIPATIONS_COLLECTION)
    {
        _telemetry = telemetry;
        _clientIdentity = clientIdentity;
    }

    protected override UpdateDefinition<ParticipationModel> GetUpdateDefinition(ParticipationModel document)
    {
        using var activity = _telemetry.StartActivity(
            nameof(ParticipationEventScopedMongoRepository),
            nameof(GetUpdateDefinition)
        );

        try
        {
            return Builders<ParticipationModel>
                .Update.Set(x => x.DomainVersion, document.DomainVersion)
                .Set(x => x.Category, document.Category)
                .Set(x => x.Competition, document.Competition)
                .Set(x => x.Combination, document.Combination)
                .Set(x => x.Phases, document.Phases)
                .Set(x => x.Total, document.Total)
                .Set(x => x.EventId, document.EventId)
                .Set(x => x.Eliminated, document.Eliminated);
        }
        catch (Exception ex)
        {
            Activity.Current.TagException(ex);
            throw;
        }
    }

    /// <summary>
    /// Saves a change that clients must hear about. The pending notice is added in the same write, so the event bus
    /// announces the change and the writer is recorded for the client that made it.
    /// </summary>
    public async Task UpdateAndAnnounceChange(ParticipationModel document)
    {
        await EnsureEventNotFinalized(document.EventId);

        var notice = new OutboxNotice { WriterId = _clientIdentity.ClientId ?? string.Empty };
        var update = Builders<ParticipationModel>.Update.Combine(
            GetUpdateDefinition(document),
            Builders<ParticipationModel>.Update.Push(x => x.PendingNotices, notice)
        );
        await GetCollection().UpdateOneAsync(GetItemFilter(document), update);
    }
}
