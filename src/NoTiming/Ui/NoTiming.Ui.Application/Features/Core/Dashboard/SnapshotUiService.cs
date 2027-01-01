using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NC.Exceptions;
using NC.Injection;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Ui.Contracts.Features.Snapshots;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>
/// Snapshot selection for the dashboard. The participations come from the realtime cache and the selected numbers from
/// <see cref="ISnapshotDrafts"/>, which keeps the captured times until they are recorded. A participation is never copied
/// here.
/// </summary>
public class SnapshotUiService
    : NStatefulService,
        ISnapshotService,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>,
        IScoped
{
    readonly INoTimingSocketContext _socketContext;
    readonly ChangeListener<Participation> _changes;
    readonly IParticipationRepository _participations;
    readonly ISnapshotDrafts _drafts;
    readonly TimeProvider _time;
    readonly Dictionary<int, (string Time, string? Reason)> _refusals = [];

    public SnapshotUiService(
        INoTimingSocketContext socketContext,
        ISnapshotDrafts drafts,
        IParticipationRepository participations,
        ChangeListener<Participation> changes,
        TimeProvider time
    )
    {
        _socketContext = socketContext;
        _drafts = drafts;
        _participations = participations;
        _changes = changes;
        _time = time;
        Observe(_drafts, EmitChanged);
    }

    /// <summary>The in-progress participations that are not selected for a snapshot.</summary>
    public IReadOnlyList<Participation> Participations
    {
        get
        {
            var selected = _drafts.Selections.Select(x => x.Number).ToHashSet();
            return _changes.Cache.Where(x => IsInProgress(x) && !selected.Contains(x.Combination.Number)).ToList();
        }
    }

    public IReadOnlyList<Participation> ParticipationsToSnapshot =>
        Snapshots.Select(x => FindByNumber(x.Number)).OfType<Participation>().ToList();

    /// <summary>
    /// The selected numbers. A captured time is always here, even if the participation finished or was eliminated meanwhile,
    /// so that it is never lost without the person knowing.
    /// </summary>
    public IReadOnlyList<Snapshot> Snapshots =>
        _drafts
            .Selections.Where(x =>
                x.Timestamp != null || FindByNumber(x.Number) is not { } participation || IsInProgress(participation)
            )
            .ToList();

    public IReadOnlyList<SnapshotGroup> History => _drafts.History;
    public int UnsavedCount => _drafts.UnsavedCount;

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext.Event == null)
        {
            return false;
        }

        // The captured times come first, because they have to show even when the participations can't be read.
        await _drafts.Load(_socketContext.Event.Id);
        await _changes.Reload();

        return Participations.Any() || _drafts.Selections.Any() || _drafts.History.Any();
    }

    public void Capture(Snapshot snapshot)
    {
        GuardHelper.ThrowIfDefault(snapshot);
        UpdateTimestamp(snapshot, new Timestamp(_time.GetLocalNow()));
    }

    public void SelectForSnapshot(Participation participation)
    {
        GuardHelper.ThrowIfDefault(participation);

        var number = participation.Combination.Number;
        if (_drafts.Selections.Any(x => x.Number == number))
        {
            return;
        }

        _drafts.Save(
            new Snapshot(
                number,
                participation.Combination.Athlete.Name,
                participation.Combination.Athlete.NameEnglish,
                englishNames: participation.Competition.EnglishNames
            ),
            seen: null
        );
    }

    public void Remove(Snapshot snapshot)
    {
        GuardHelper.ThrowIfDefault(snapshot);
        _drafts.Remove(snapshot);
    }

    public async Task<IReadOnlyList<SnapshotEntryOutcome>> Publish(SnapshotType snapshotType)
    {
        var readySnapshots = Snapshots.Where(x => x.Timestamp != null).ToList();
        if (readySnapshots.Count == 0)
        {
            return [];
        }

        // The person may open another event before the answer arrives.
        GuardHelper.ThrowIfDefault(_socketContext.Event);
        var eventId = _socketContext.Event.Id;
        var outcome = await _participations.ApplySnapshots(new SnapshotGroup(readySnapshots, snapshotType));
        var refused = outcome.Entries.Where(x => x.IsRefused).ToDictionary(x => x.Number);
        foreach (var snapshot in readySnapshots.Where(_ => _socketContext.Event?.Id == eventId))
        {
            _refusals.Remove(snapshot.Number);
            if (refused.TryGetValue(snapshot.Number, out var refusal))
            {
                _refusals[snapshot.Number] = (snapshot.Timestamp!.ToString(), refusal.Reason);
            }
        }

        // Only an answer moves a time to the history. One without an answer stays selected too.
        var answered = outcome.Entries.Select(x => x.Number).ToHashSet();
        var recorded = readySnapshots
            .Where(x => answered.Contains(x.Number) && !refused.ContainsKey(x.Number))
            .ToList();
        if (recorded.Count > 0)
        {
            _drafts.MarkSent(eventId, new SnapshotGroup(recorded, snapshotType));
        }

        EmitChanged();
        return outcome.Entries;
    }

    public string? GetRefusalReason(Snapshot snapshot)
    {
        return _refusals.TryGetValue(snapshot.Number, out var refusal) && refusal.Time == snapshot.Timestamp?.ToString()
            ? refusal.Reason
            : null;
    }

    public async Task<IReadOnlyList<SnapshotEntryOutcome>> RePublish(
        SnapshotGroup snapshotGroup,
        SnapshotType snapshotType
    )
    {
        GuardHelper.ThrowIfDefault(snapshotGroup);
        var snapshotGroupToPublish = new SnapshotGroup(snapshotGroup.Entries, snapshotType);
        return (await _participations.ApplySnapshots(snapshotGroupToPublish)).Entries;
    }

    public void UpdateTimestamp(Snapshot snapshot, Timestamp timestamp)
    {
        GuardHelper.ThrowIfDefault(snapshot);
        GuardHelper.ThrowIfDefault(timestamp);

        var selected = _drafts.Selections.FirstOrDefault(x => x.Number == snapshot.Number);
        if (selected == null)
        {
            return;
        }

        _drafts.Save(
            new Snapshot(selected.Number, selected.Name, selected.NameEnglish, timestamp, selected.EnglishNames),
            snapshot.Timestamp
        );
    }

    public Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        // The cache already holds the change, so the lists derived from it only need a re-render.
        EmitChanged();
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _refusals.Clear();
        _drafts.Clear();
        ClearState();
        return Task.CompletedTask;
    }

    Participation? FindByNumber(int number)
    {
        return _changes.Cache.FirstOrDefault(x => x.Combination.Number == number);
    }

    static bool IsInProgress(Participation participation)
    {
        return !participation.IsComplete() && !participation.IsEliminated();
    }
}
