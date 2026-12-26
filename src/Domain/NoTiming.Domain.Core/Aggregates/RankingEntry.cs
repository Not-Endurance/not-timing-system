namespace NoTiming.Domain.Core.Aggregates;

public class RankingEntry : Aggregate // TODO: refacator in a proper aggregate
{
    // Version 2: stored with the participation's id in place of a copy of the participation.
    const int DOMAIN_VERSION = 2;

    public RankingEntry(
        Participation? participation,
        int? rank,
        bool isNotRanked,
        int? id = null,
        int? storedDomainVersion = null
    )
        : base(id, DOMAIN_VERSION, storedDomainVersion)
    {
        Participation = Required(nameof(Participation), participation);
        Rank = rank;
        IsNotRanked = isNotRanked;
    }

    public Participation Participation { get; internal set; }
    public int? Rank { get; internal set; }
    public bool IsNotRanked { get; }

    public override string ToString()
    {
        return IsNotRanked ? $"{X_string} {Participation}" : Participation.ToString();
    }
}
