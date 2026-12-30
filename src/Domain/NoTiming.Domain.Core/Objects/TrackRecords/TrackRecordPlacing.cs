using NoTiming.Domain.Enums;

namespace NoTiming.Domain.Core.Objects.TrackRecords;

/// <summary>The place of a ride in one ranking.</summary>
public sealed record TrackRecordPlacing
{
    public TrackRecordPlacing(string ranking, ParticipationCategory category, int rank)
    {
        Ranking = ranking;
        Category = category;
        Rank = rank;
    }

    public string Ranking { get; }
    public ParticipationCategory Category { get; }
    public int Rank { get; }
}
