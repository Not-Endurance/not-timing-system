using NoTiming.Application.Contracts.Shared;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Contracts.Core.Models;

public class RankingEntryModel : IParticipationReference
{
    public static RankingEntryModel MapFrom(RankingEntry rankingEntry)
    {
        return new RankingEntryModel
        {
            DomainVersion = rankingEntry.DomainVersion,
            ParticipationId = rankingEntry.Participation.Id,
            Participation = ParticipationModel.MapFrom(rankingEntry.Participation),
            Rank = rankingEntry.Rank,
            IsNotRanked = rankingEntry.IsNotRanked,
        };
    }

    public int DomainVersion { get; set; }

    // Stored in place of the participation. Not part of the API's JSON: clients send and receive the whole participation.
    [Newtonsoft.Json.JsonIgnore]
    public int ParticipationId { get; set; }
    public ParticipationModel Participation { get; set; } = default!;
    public int? Rank { get; set; }
    public bool IsNotRanked { get; init; }

    public RankingEntry MapToEntity()
    {
        var participation = Participation.MapToEntity();
        return new RankingEntry(participation, Rank, IsNotRanked, storedDomainVersion: DomainVersion);
    }
}
