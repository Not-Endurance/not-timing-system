using System.Diagnostics;
using MongoDB.Driver;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Api.Application.Mongo.Repositories;

public class HandoutEventScopedMongoRepository : ParticipationReferencingMongoRepository<HandoutModel>
{
    readonly ITelemetryService _telemetry;

    public HandoutEventScopedMongoRepository(IMongoContext context, ITelemetryService telemetry)
        : base(context, MongoConstants.NTS_DATABASE, MongoConstants.HANDOUTS_COLLECTION)
    {
        _telemetry = telemetry;
    }

    protected override IEnumerable<IParticipationReference> GetReferences(HandoutModel document)
    {
        return [document];
    }

    protected override UpdateDefinition<HandoutModel> GetUpdateDefinition(HandoutModel document)
    {
        using var activity = _telemetry.StartActivity(
            nameof(HandoutEventScopedMongoRepository),
            nameof(GetUpdateDefinition)
        );

        try
        {
            return Builders<HandoutModel>
                .Update.Set(x => x.DomainVersion, document.DomainVersion)
                .Set(x => x.EventId, document.EventId)
                .Set(x => x.ParticipationId, document.ParticipationId);
        }
        catch (Exception ex)
        {
            Activity.Current.TagException(ex);
            throw;
        }
    }
}
