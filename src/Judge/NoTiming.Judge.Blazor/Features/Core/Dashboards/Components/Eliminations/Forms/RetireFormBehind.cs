using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;

namespace NoTiming.Judge.Blazor.Features.Core.Dashboards.Components.Eliminations.Forms;

public abstract class RetireFormBehind : NComponent
{
    [Inject]
    IParticipationRepository ParticipationRepository { get; set; } = default!;

    [Inject]
    IParticipationContext ParticipationContext { get; set; } = default!;

    [Parameter]
    public Retired? Retired { get; set; }

    protected async Task RetireSafe()
    {
        await ParticipationRepository.Retire(ParticipationContext.RequireSelected().Id);
    }
}
