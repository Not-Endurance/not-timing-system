using NC.Application.Behinds.Adapters;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;

namespace NoTiming.Ui.Contracts.Features.Snapshots;

public interface ISnapshotService : IStatefulService
{
    IReadOnlyList<Participation> Participations { get; }
    IReadOnlyList<Participation> ParticipationsToSnapshot { get; }
    IReadOnlyList<Snapshot> Snapshots { get; }
    IReadOnlyList<SnapshotGroup> History { get; }

    /// <summary>How many of the captured times are only on this device so far.</summary>
    int UnsavedCount { get; }

    /// <summary>
    /// Sends the captured times, and returns an answer for each. The recorded ones move to the history. The refused ones
    /// stay selected, so the person can correct, resend or remove them. The result is empty when no time is captured.
    /// </summary>
    Task<IReadOnlyList<SnapshotEntryOutcome>> Publish(SnapshotType snapshotType);

    /// <summary>Why this time was refused when it was last sent, or null. A corrected time has no reason yet.</summary>
    string? GetRefusalReason(Snapshot snapshot);
    Task<IReadOnlyList<SnapshotEntryOutcome>> RePublish(SnapshotGroup snapshotGroup, SnapshotType snapshotType);
    void Capture(Snapshot snapshot);
    void SelectForSnapshot(Participation participation);
    void Remove(Snapshot snapshot);
    void UpdateTimestamp(Snapshot snapshot, Timestamp timestamp);
}
