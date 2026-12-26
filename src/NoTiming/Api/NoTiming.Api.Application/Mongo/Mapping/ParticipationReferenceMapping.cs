using MongoDB.Bson.Serialization;
using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Api.Application.Mongo.Mapping;

/// <summary>
/// Keeps the participation itself out of the documents that point to one, so only its id is written. Register this after the
/// Mongo conventions, because a class map takes the conventions that exist when it is created.
/// </summary>
public static class ParticipationReferenceMapping
{
    public static void Register()
    {
        Map<RankingEntryModel>();
        Map<HandoutModel>();
    }

    static void Map<T>()
        where T : IParticipationReference
    {
        BsonClassMap.TryRegisterClassMap<T>(map =>
        {
            map.AutoMap();
            map.UnmapMember(x => x.Participation);
        });
    }
}
