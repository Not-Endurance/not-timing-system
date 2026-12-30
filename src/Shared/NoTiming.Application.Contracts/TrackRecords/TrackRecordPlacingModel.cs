using NoTiming.Domain.Core.Objects.TrackRecords;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Contracts.TrackRecords;

public class TrackRecordPlacingModel
{
    public static TrackRecordPlacingModel MapFrom(TrackRecordPlacing placing)
    {
        return new TrackRecordPlacingModel
        {
            Ranking = placing.Ranking,
            Category = placing.Category,
            Rank = placing.Rank,
        };
    }

    public string Ranking { get; init; } = default!;
    public ParticipationCategory Category { get; init; }
    public int Rank { get; init; }

    public TrackRecordPlacing MapToEntity()
    {
        return new TrackRecordPlacing(Ranking, Category, Rank);
    }
}
