using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Core;

namespace NoTiming.Judge.Blazor.Features.Core.Dashboards.Components.Eliminations.Forms.Shared;

public abstract class EliminationFormBehind : NComponent
{
    [Inject]
    IParticipationRepository ParticipationRepository { get; set; } = default!;

    [Inject]
    IParticipationContext ParticipationContext { get; set; } = default!;

    protected bool IsEliminated => ParticipationContext.Selected?.Eliminated != null;

    [Parameter, EditorRequired]
    public Func<Task> SubmitSafe { get; set; } = default!;

    protected async Task OnRestore()
    {
        try
        {
            await ParticipationRepository.RestoreQualification(ParticipationContext.RequireSelected().Id);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task OnSubmit()
    {
        try
        {
            await SubmitSafe();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
