using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NC.Injection;
using NoTiming.Application.UserSession;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;
using NoTiming.Ui.Contracts.Features.Dashboard;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>Keeps only the ids of the watched participations. The participations come from the realtime cache.</summary>
public class WatchlistService
    : NStatefulService,
        IWatchlistService,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>,
        IScoped
{
    // _gate keeps a list from being read while a change is stored, because it could miss that change.
    readonly IUiUserSession _session;
    readonly ChangeListener<Participation> _changes;
    readonly SemaphoreSlim _gate = new(1, 1);
    HashSet<int> _watchedIds = [];

    public WatchlistService(IUiUserSession session, ChangeListener<Participation> changes)
    {
        _session = session;
        _changes = changes;
    }

    public bool CanWatch { get; private set; }

    public IReadOnlyList<Participation> Watched =>
        _changes.Cache.Where(x => _watchedIds.Contains(x.Id)).OrderBy(x => x.Combination.Number).ToList();

    protected override async Task<bool> InitializeState()
    {
        await _gate.WaitAsync();
        try
        {
            var state = await _session.GetCurrent();
            CanWatch = state != null;
            _watchedIds = [.. state?.WatchedParticipationIds ?? []];
            return CanWatch;
        }
        finally
        {
            _gate.Release();
        }
    }

    public bool IsWatched(int participationId)
    {
        return _watchedIds.Contains(participationId);
    }

    public async Task Toggle(int participationId)
    {
        await _gate.WaitAsync();
        try
        {
            if (!CanWatch)
            {
                return;
            }

            if (_watchedIds.Contains(participationId))
            {
                await _session.Unwatch(participationId);
                _watchedIds = _watchedIds.Where(x => x != participationId).ToHashSet();
            }
            else
            {
                await _session.Watch(participationId);
                _watchedIds = [.. _watchedIds, participationId];
            }
        }
        finally
        {
            _gate.Release();
        }

        EmitChanged();
    }

    public Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        // The cache already holds the change, so the list only needs a re-render.
        EmitChanged();
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        CanWatch = false;
        _watchedIds = [];
        ClearState();
        return Task.CompletedTask;
    }
}
