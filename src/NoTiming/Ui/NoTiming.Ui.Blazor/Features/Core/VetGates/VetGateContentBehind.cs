using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Ui.Blazor.Features.Socket;
using NoTiming.Ui.Contracts.Features.Performance;

namespace NoTiming.Ui.Blazor.Features.Core.VetGates;

public class VetGateContentBehind : NStatefulComponent
{
    int? _selectedId;

    [Inject]
    IVetGateAccess Access { get; set; } = default!;

    [Inject]
    IPerformanceParticipations PerformanceParticipations { get; set; } = default!;

    [Inject]
    BlazorSocketService BlazorSocketService { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    protected bool CanRecord => Access.CanRecordVetGate;

    /// <summary>Everyone in the event, because a finished or eliminated horse is still inspected.</summary>
    protected IReadOnlyList<Participation> Participations => PerformanceParticipations.Participations;

    protected Participation? Selected => Participations.FirstOrDefault(x => x.Id == _selectedId);

    protected VetGateFormModel? Model { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        await Observe(Access);
        await Observe(PerformanceParticipations);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!firstRender)
        {
            return;
        }

        // The access depends on the event, so it is known only once the event is connected.
        await BlazorSocketService.EnsureConnected();
        if (!CanRecord)
        {
            Navigator.NavigateTo(Routes.PERFORMANCE_PAGE);
        }
    }

    protected override void OnBeforeRender()
    {
        var phase = Selected?.Phases.FirstOrDefault(x => x.Id == Model?.Id);
        if (phase == null)
        {
            Model = null;
            return;
        }

        Model?.Refresh(phase);
    }

    protected void Select(Participation? participation)
    {
        try
        {
            // The search field clears its value while someone types, and that isn't a choice.
            if (participation == null)
            {
                return;
            }

            _selectedId = participation.Id;
            SelectPhase(participation.Phases.LastOrDefault(x => x.ArriveTime != null) ?? participation.Phases.First());
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected void SelectPhase(Phase phase)
    {
        if (_selectedId is { } participationId)
        {
            Model = new VetGateFormModel(participationId, phase);
        }
    }

    protected Task ShowSaved(VetGateFormModel model)
    {
        var saved = Selected?.Phases.FirstOrDefault(x => x.Id == model.Id);
        if (saved != null)
        {
            model.MapFrom(saved);
        }

        StateHasChanged();
        return Task.CompletedTask;
    }

    protected Task<IEnumerable<Participation?>> Search(string term, CancellationToken _)
    {
        var found = string.IsNullOrWhiteSpace(term)
            ? Participations
            : Participations.Where(x => x.ToString().Contains(term, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(found.Cast<Participation?>());
    }
}
