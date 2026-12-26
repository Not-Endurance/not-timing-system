using MediatR;
using NC.Application.Behinds.Adapters;
using NC.Application.RealtimeChange;
using NC.Async.Extensions;
using NC.Exceptions;
using NC.Injection;
using NC.Krud.Abstractions;
using NC.Startup;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations;
using NoTiming.Domain.Core.Events;
using NoTiming.Judge.Contracts.Features.Core.Dashboard;

namespace NoTiming.Judge.Features.Core;

/// <summary>
/// Holds the judge's view of the participations. Every change is stored in the cache before <see cref="Changed{Participation}"/>
/// is dispatched, whether this judge made it through a command or another client made it, so this service reads the
/// state from the cache and never applies one itself.
/// </summary>
public class JudgeParticipationService
    : NStatefulService,
        IKrudFormService<PhaseUpdateModel>,
        IInspectionService,
        IEliminationService,
        IParticipationContext,
        INotificationHandler<Changed<Participation>>,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>,
        IStartupInitializerAsync,
        IScoped
{
    readonly List<int> _recentlyChanged = [];
    readonly IParticipationRepository _commands;
    readonly ChangeListener<Participation> _changes;
    readonly INoTimingSocketContext _socketContext;
    Participation? _selectedParticipation;

    public JudgeParticipationService(
        INoTimingSocketContext socketContext,
        ChangeListener<Participation> changes,
        IParticipationRepository commands
    )
    {
        _socketContext = socketContext;
        _changes = changes;
        _commands = commands;
    }

    public IReadOnlyList<int> RecentlyChanged => _recentlyChanged;
    public IReadOnlyList<Participation> Participations => _changes.Cache;
    public bool IsInspectionRequested => Selected?.Phases.Current.IsRequiredInspectionRequested ?? false;
    public bool IsRepresentRequested => Selected?.Phases.Current.IsReinspectionRequested ?? false;
    public bool IsEliminated => Selected?.Eliminated != null;
    public Participation? Selected
    {
        get => _selectedParticipation;
        set
        {
            _selectedParticipation = value;
            var number = _selectedParticipation?.Combination.Number;
            if (number != null)
            {
                _recentlyChanged.Remove(number.Value);
            }
            EmitChanged();
        }
    }

    protected override async Task<bool> InitializeState()
    {
        if (!_socketContext.IsConnected)
        {
            return false;
        }
        var selected = _selectedParticipation;
        await _changes.Reload();
        Selected = ResolveSelectedParticipation(selected);
        return Participations.Any();
    }

    public async Task RunAtStartupAsync()
    {
        await InitializeState();
    }

    /// <summary>
    /// A participation changed, by this judge or by another client. The cache already holds the state. The selection
    /// follows the change, and the participation is marked as recently changed for both kinds of change.
    /// </summary>
    public Task Handle(Changed<Participation> notification, CancellationToken cancellationToken)
    {
        var participation = _changes.Cache.Find(notification.Id);
        if (participation is null)
        {
            return Task.CompletedTask;
        }

        if (Selected?.Id == participation.Id)
        {
            _selectedParticipation = participation;
        }

        var number = participation.Combination.Number;
        if (!_recentlyChanged.Contains(number))
        {
            _recentlyChanged.Add(number);
        }

        EmitChanged();
        return Task.CompletedTask;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        _selectedParticipation = null;
        _recentlyChanged.Clear();
        ClearState();
        return Task.CompletedTask;
    }

    public Task Create(PhaseUpdateModel item)
    {
        throw new NotImplementedException();
    }

    public async Task Update(PhaseUpdateModel model)
    {
        await _commands.UpdatePhase(model);
    }

    public async Task RequestRepresent(bool isRequested)
    {
        await _commands.SetRepresentation(GuardSelected().Id, isRequested);
    }

    public async Task RequestInspection(bool isRequested)
    {
        await _commands.SetInspection(GuardSelected().Id, isRequested);
    }

    public async Task Withdraw()
    {
        await _commands.Withdraw(GuardSelected().Id);
    }

    public async Task Retire()
    {
        await _commands.Retire(GuardSelected().Id);
    }

    public async Task FinishNotRanked(string reason)
    {
        await _commands.FinishNotRanked(GuardSelected().Id, reason);
    }

    public async Task Disqualify(DisqualifyCode[] dqCodes, string? reason)
    {
        await _commands.Disqualify(GuardSelected().Id, dqCodes, reason);
    }

    public async Task FailToQualify(FailToQualifyCode[] ftqCodes, string? reason)
    {
        await _commands.FailToQualify(GuardSelected().Id, ftqCodes, reason);
    }

    public async Task RestoreQualification()
    {
        await _commands.RestoreQualification(GuardSelected().Id);
    }

    Participation GuardSelected()
    {
        GuardHelper.ThrowIfDefault(Selected);
        return Selected!;
    }

    Participation? ResolveSelectedParticipation(Participation? selected)
    {
        if (!Participations.Any())
        {
            return null;
        }
        if (selected == null)
        {
            return Participations.FirstOrDefault();
        }

        return Participations.FirstOrDefault(x => x.Id == selected.Id)
            ?? Participations.FirstOrDefault(x => x.Combination.Number == selected.Combination.Number)
            ?? Participations.FirstOrDefault();
    }
}
