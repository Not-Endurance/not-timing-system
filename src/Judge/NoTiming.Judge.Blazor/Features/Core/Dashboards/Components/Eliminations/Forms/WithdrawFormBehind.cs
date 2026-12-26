using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;

namespace NoTiming.Judge.Blazor.Features.Core.Dashboards.Components.Eliminations.Forms;

public abstract class WithdrawFormBehind : NComponent
{
    [Inject]
    IParticipationRepository ParticipationRepository { get; set; } = default!;

    [Inject]
    IParticipationContext ParticipationContext { get; set; } = default!;

    [Parameter]
    public Withdrawn? Withdrawn { get; set; } = default!;

    protected async Task WithdrawSafe()
    {
        await ParticipationRepository.Withdraw(ParticipationContext.RequireSelected().Id);
    }
}
