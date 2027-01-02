using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Contracts.Core;

/// <summary>What the API did with a sent group: an answer for every time, and the participations that changed.</summary>
public sealed record SnapshotOutcome
{
    public SnapshotOutcome(IReadOnlyList<Participation> applied, IReadOnlyList<SnapshotEntryOutcome> entries)
    {
        Applied = applied;
        Entries = entries;
    }

    public IReadOnlyList<Participation> Applied { get; }
    public IReadOnlyList<SnapshotEntryOutcome> Entries { get; }
}
