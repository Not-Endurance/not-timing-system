namespace NoTiming.Domain.Core.Aggregates;

public class RankingEntry : Aggregate // TODO: refacator in a proper aggregate
{
    public RankingEntry(
        Participation? participation,
        int? rank,
        bool isNotRanked,
        int? id = null,
        int? storedDomainVersion = null
    )
        : base(id, storedDomainVersion)
    {
        Participation = Required(nameof(Participation), participation);
        Rank = rank;
        IsNotRanked = isNotRanked;
    }

    public Participation Participation { get; internal set; }
    public int? Rank { get; internal set; }
    public bool IsNotRanked { get; }

    // Version 2: stored with the participation's id in place of a copy of the participation.
    public override int DomainVersion => 2;

    public override string ToString()
    {
        return IsNotRanked ? $"{X_string} {Participation}" : Participation.ToString();
    }
}
