using System.Diagnostics;
using MongoDB.Driver;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Shared;

namespace NoTiming.Api.Application.Mongo.Repositories;

public class HandoutEventScopedMongoRepository : ReferencingMongoRepository<HandoutModel, ParticipationModel>
{
    readonly ITelemetryService _telemetry;

    public HandoutEventScopedMongoRepository(IMongoContext context, ITelemetryService telemetry)
        : base(
            context,
            MongoConstants.NTS_DATABASE,
            MongoConstants.HANDOUTS_COLLECTION,
            MongoConstants.PARTICIPATIONS_COLLECTION
        )
    {
        _telemetry = telemetry;
    }

    protected override IEnumerable<IReferencing<ParticipationModel>> GetReferences(HandoutModel document)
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
                .Set(x => x.Participation, document.Participation);
        }
        catch (Exception ex)
        {
            Activity.Current.TagException(ex);
            throw;
        }
    }
}
