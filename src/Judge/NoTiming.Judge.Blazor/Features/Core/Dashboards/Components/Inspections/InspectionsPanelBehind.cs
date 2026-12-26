using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Core;

namespace NoTiming.Judge.Blazor.Features.Core.Dashboards.Components.Inspections;

public class InspectionsPanelBehind : NStatefulComponent
{
    [Inject]
    IParticipationRepository ParticipationRepository { get; set; } = default!;

    [Inject]
    IParticipationContext ParticipationContext { get; set; } = default!;

    protected bool IsRepresentRequested =>
        ParticipationContext.Selected?.Phases.Current.IsReinspectionRequested ?? false;

    protected bool IsInspectionRequested =>
        ParticipationContext.Selected?.Phases.Current.IsRequiredInspectionRequested ?? false;

    protected override async Task OnInitializedAsync()
    {
        await Observe(ParticipationContext);
    }

    protected async Task HandleRepresentChanged(bool isRequested)
    {
        try
        {
            await ParticipationRepository.SetRepresentation(ParticipationContext.RequireSelected().Id, isRequested);
        }
        catch (Exception ex)
        {
            Handle(ex);
            await InvokeRender();
        }
    }

    protected async Task HandleInspectionChanged(bool isRequested)
    {
        try
        {
            await ParticipationRepository.SetInspection(ParticipationContext.RequireSelected().Id, isRequested);
        }
        catch (Exception ex)
        {
            Handle(ex);
            await InvokeRender();
        }
    }
}
