using System.Diagnostics;
using MongoDB.Driver;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Shared;

namespace NoTiming.Api.Application.Mongo.Repositories;

public class RankingEventScopedMongoRepository : ReferencingMongoRepository<RankingModel, ParticipationModel>
{
    readonly ITelemetryService _telemetry;

    public RankingEventScopedMongoRepository(IMongoContext context, ITelemetryService telemetry)
        : base(
            context,
            MongoConstants.NTS_DATABASE,
            MongoConstants.RANKINGS_COLLECTION,
            MongoConstants.PARTICIPATIONS_COLLECTION
        )
    {
        _telemetry = telemetry;
    }

    protected override IEnumerable<IReferencing<ParticipationModel>> GetReferences(RankingModel document)
    {
        return document.Entries;
    }

    protected override UpdateDefinition<RankingModel> GetUpdateDefinition(RankingModel document)
    {
        using var activity = _telemetry.StartActivity(
            nameof(RankingEventScopedMongoRepository),
            nameof(GetUpdateDefinition)
        );

        try
        {
            return Builders<RankingModel>
                .Update.Set(x => x.DomainVersion, document.DomainVersion)
                .Set(x => x.Name, document.Name)
                .Set(x => x.EnglishNames, document.EnglishNames)
                .Set(x => x.Category, document.Category)
                .Set(x => x.FeiEventId, document.FeiEventId)
                .Set(x => x.FeiEventCode, document.FeiEventCode)
                .Set(x => x.FeiCompetitionId, document.FeiCompetitionId)
                .Set(x => x.FeiRule, document.FeiRule)
                .Set(x => x.FeiScheduleNumber, document.FeiScheduleNumber)
                .Set(x => x.EventId, document.EventId)
                .Set(x => x.Entries, document.Entries);
        }
        catch (Exception ex)
        {
            Activity.Current.TagException(ex);
            throw;
        }
    }
}
