using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NC.Exceptions;
using NC.Injection;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.UserSession;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Ui.Contracts.Features.Snapshots;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>
/// Snapshot selection for the dashboard. The participations come from the realtime cache, so this service only keeps
/// the selection itself: the snapshot numbers and their snapshot entries. A participation is never copied here.
/// </summary>
public class SnapshotUiService
    : NStatefulService,
        ISnapshotService,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>,
        IScoped
{
    readonly List<SnapshotGroup> _history = [];
    readonly INoTimingSocketContext _socketContext;
    readonly ChangeListener<Participation> _changes;
    readonly List<int> _selectedNumbers = [];
    readonly IParticipationRepository _participations;
    readonly object _snapshotSelectionPersistenceLock = new();
    readonly List<Snapshot> _snapshots = [];
    readonly TimeProvider _time;
    readonly IUiUserSession _userSessionService;
    Task _snapshotSelectionPersistence = Task.CompletedTask;

    public SnapshotUiService(
        INoTimingSocketContext socketContext,
        IUiUserSession userSessionService,
        IParticipationRepository participations,
        ChangeListener<Participation> changes,
        TimeProvider time
    )
    {
        _socketContext = socketContext;
        _userSessionService = userSessionService;
        _participations = participations;
        _changes = changes;
        _time = time;
    }

    /// <summary>The in-progress participations that are not selected for a snapshot.</summary>
    public IReadOnlyList<Participation> Participations =>
        _changes.Cache.Where(x => IsInProgress(x) && !_selectedNumbers.Contains(x.Combination.Number)).ToList();

    public IReadOnlyList<Participation> ParticipationsToSnapshot =>
        _selectedNumbers.Select(FindByNumber).OfType<Participation>().ToList();

    public IReadOnlyList<Snapshot> Snapshots => _snapshots;
    public IReadOnlyList<SnapshotGroup> History => _history;

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext.Event == null)
        {
            return false;
        }

        await _changes.Reload();
        var session = await _userSessionService.GetCurrent();

        _selectedNumbers.Clear();
        _snapshots.Clear();
        _history.Clear();
        _history.AddRange(session?.GetSnapshotHistory() ?? []);
        RestoreSnapshotSelections(session?.GetSnapshotSelections() ?? []);

        return Participations.Any() || _selectedNumbers.Any() || _history.Any();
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
        if (_selectedNumbers.Contains(number))
        {
            return;
        }

        _selectedNumbers.Add(number);
        _snapshots.Add(
            new Snapshot(
                number,
                participation.Combination.Athlete.Name,
                participation.Combination.Athlete.NameEnglish,
                englishNames: participation.Competition.EnglishNames
            )
        );
        QueueSnapshotSelectionPersistence();
        EmitChanged();
    }

    public void Remove(Snapshot snapshot)
    {
        GuardHelper.ThrowIfDefault(snapshot);

        if (_snapshots.All(x => x.Number != snapshot.Number))
        {
            return;
        }

        FlushSnapshots([snapshot.Number]);
        QueueSnapshotSelectionPersistence();
        EmitChanged();
    }

    public async Task<bool> Publish(SnapshotType snapshotType)
    {
        var readySnapshots = _snapshots.Where(x => x.Timestamp != null).ToList();
        if (readySnapshots.Count == 0)
        {
            return false;
        }

        var snapshotGroup = new SnapshotGroup(readySnapshots, snapshotType);
        await _participations.ApplySnapshots(snapshotGroup);
        await DrainSnapshotSelectionPersistence();
        await _userSessionService.AppendSnapshot(snapshotGroup);

        _history.Add(snapshotGroup);
        FlushSnapshots(readySnapshots.Select(x => x.Number).ToHashSet());
        EmitChanged();
        return true;
    }

    public async Task RePublish(SnapshotGroup snapshotGroup, SnapshotType snapshotType)
    {
        GuardHelper.ThrowIfDefault(snapshotGroup);
        var snapshotGroupToPublish = new SnapshotGroup(snapshotGroup.Entries, snapshotType);
        await _participations.ApplySnapshots(snapshotGroupToPublish);
    }

    public void UpdateTimestamp(Snapshot snapshot, Timestamp timestamp)
    {
        GuardHelper.ThrowIfDefault(snapshot);
        GuardHelper.ThrowIfDefault(timestamp);

        var existingSnapshot = _snapshots.FirstOrDefault(x => x.Number == snapshot.Number);
        if (existingSnapshot == null)
        {
            return;
        }

        existingSnapshot.Timestamp = timestamp;
        QueueSnapshotSelectionPersistence();
        EmitChanged();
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
        _selectedNumbers.Clear();
        _snapshots.Clear();
        _history.Clear();
        ClearState();
        return Task.CompletedTask;
    }

    void FlushSnapshots(HashSet<int> participationNumbers)
    {
        if (participationNumbers.Count == 0)
        {
            return;
        }

        _selectedNumbers.RemoveAll(participationNumbers.Contains);
        _snapshots.RemoveAll(x => participationNumbers.Contains(x.Number));
    }

    void RestoreSnapshotSelections(IReadOnlyList<Snapshot> snapshots)
    {
        foreach (var snapshot in snapshots)
        {
            if (_selectedNumbers.Contains(snapshot.Number) || FindInProgress(snapshot.Number) is null)
            {
                continue;
            }

            _selectedNumbers.Add(snapshot.Number);
            _snapshots.Add(CopySnapshot(snapshot));
        }
    }

    Participation? FindByNumber(int number)
    {
        return _changes.Cache.FirstOrDefault(x => x.Combination.Number == number);
    }

    Participation? FindInProgress(int number)
    {
        return _changes.Cache.FirstOrDefault(x => x.Combination.Number == number && IsInProgress(x));
    }

    static bool IsInProgress(Participation participation)
    {
        return !participation.IsComplete() && !participation.IsEliminated();
    }

    void QueueSnapshotSelectionPersistence()
    {
        var snapshots = _snapshots.Select(CopySnapshot).ToArray();

        lock (_snapshotSelectionPersistenceLock)
        {
            _snapshotSelectionPersistence = PersistSnapshotSelectionsAfter(_snapshotSelectionPersistence, snapshots);
        }
    }

    async Task PersistSnapshotSelectionsAfter(Task previous, IReadOnlyCollection<Snapshot> snapshots)
    {
        await Task.Yield();

        try
        {
            await previous;
        }
        catch
        {
            // Previous selection persistence is intentionally best effort.
        }

        try
        {
            await _userSessionService.ReplaceSnapshotSelections(snapshots);
        }
        catch
        {
            // Snapshot selection persistence must not block witness timing flow.
        }
    }

    async Task DrainSnapshotSelectionPersistence()
    {
        while (true)
        {
            var persistence = GetSnapshotSelectionPersistence();

            try
            {
                await persistence;
            }
            catch
            {
                // Background persistence failures are intentionally ignored.
            }

            if (ReferenceEquals(persistence, GetSnapshotSelectionPersistence()))
            {
                return;
            }
        }
    }

    Task GetSnapshotSelectionPersistence()
    {
        lock (_snapshotSelectionPersistenceLock)
        {
            return _snapshotSelectionPersistence;
        }
    }

    static Snapshot CopySnapshot(Snapshot snapshot)
    {
        return new Snapshot(
            snapshot.Number,
            snapshot.Name,
            snapshot.NameEnglish,
            snapshot.Timestamp == null ? null : Timestamp.Copy(snapshot.Timestamp),
            snapshot.EnglishNames
        );
    }
}
