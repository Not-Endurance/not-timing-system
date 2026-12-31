using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NC.Injection;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;

namespace NoTiming.Ui.Application.Features.Core.Dashboard;

/// <summary>
/// The participations still to be started. Reads the realtime cache directly and keeps no copy, so a change only needs
/// to emit for the views to render again.
/// </summary>
public class ParticipationUiService
    : NStatefulService,
        IParticipationContext,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>,
        IScoped
{
    readonly ChangeListener<Participation> _changes;
    readonly INoTimingSocketContext? _socketContext;
    int? _selectedId;

    public ParticipationUiService(ChangeListener<Participation> changes)
        : this(changes, null) { }

    public ParticipationUiService(ChangeListener<Participation> changes, INoTimingSocketContext? socketContext)
    {
        _changes = changes;
        _socketContext = socketContext;
    }

    /// <summary>Anyone in the event, because the views offer finished and eliminated participations too.</summary>
    public Participation? Selected
    {
        get => _selectedId is { } id ? _changes.Cache.Find(id) : null;
        set
        {
            _selectedId = value?.Id;
            EmitChanged();
        }
    }

    public IReadOnlyList<Participation> Participations =>
        _changes.Cache.Where(x => !x.IsComplete() && !x.IsEliminated()).ToList();

    public IReadOnlyList<int> RecentlyChanged { get; } = [];

    protected override async Task<bool> InitializeState()
    {
        if (_socketContext?.Event == null && _socketContext != null)
        {
            return false;
        }

        await _changes.Reload();
        return Participations.Any();
    }

    public Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        EmitChanged();
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _selectedId = null;
        ClearState();
        return Task.CompletedTask;
    }
}
