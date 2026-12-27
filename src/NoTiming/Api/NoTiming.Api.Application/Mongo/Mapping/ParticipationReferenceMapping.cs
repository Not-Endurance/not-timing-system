using System.Linq.Expressions;
using MongoDB.Bson.Serialization;
using NC.Storage.Mongo;
using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Api.Application.Mongo.Mapping;

/// <summary>
/// Stores the participation of a ranking entry or a handout as its id. Register this after the Mongo conventions, because a
/// class map takes the conventions that exist when it is created.
/// </summary>
public static class ParticipationReferenceMapping
{
    const string PARTICIPATION_ID = "ParticipationId";

    public static void Register()
    {
        Map<RankingEntryModel>(x => x.Participation);
        Map<HandoutModel>(x => x.Participation);
    }

    static void Map<T>(Expression<Func<T, ParticipationModel>> participation)
    {
        BsonClassMap.TryRegisterClassMap<T>(map =>
        {
            map.AutoMap();
            map.MapMember(participation)
                .SetElementName(PARTICIPATION_ID)
                .SetSerializer(new ReferenceSerializer<ParticipationModel>(id => new ParticipationModel { Id = id }));
        });
    }
}
