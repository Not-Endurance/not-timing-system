using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Ui.Blazor.Features.Socket;
using NoTiming.Ui.Contracts.Features.Performance;

namespace NoTiming.Ui.Blazor.Features.Core.Performance;

public class PerformanceContentBehind : NStatefulComponent
{
    [Inject]
    IParticipationContext Context { get; set; } = default!;

    [Inject]
    IPerformanceParticipations PerformanceParticipations { get; set; } = default!;

    [Inject]
    BlazorSocketService BlazorSocketService { get; set; } = default!;

    [Inject]
    IVetGateAccess VetGateAccess { get; set; } = default!;

    protected bool CanRecordVetGate => VetGateAccess.CanRecordVetGate;
    protected IReadOnlyList<int> Recent => Context.RecentlyChanged;

    protected Participation? Selected
    {
        get => Context.Selected;
        set => Context.Selected = value;
    }

    protected IReadOnlyList<Participation> Participations => PerformanceParticipations.Participations;

    protected override async Task OnInitializedAsync()
    {
        await Observe(Context);
        await Observe(PerformanceParticipations);
        await Observe(VetGateAccess);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await BlazorSocketService.EnsureConnected();
        }
    }

    protected Task<IEnumerable<Participation?>> Search(string term, CancellationToken _)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return Task.FromResult(Participations.Cast<Participation?>());
            }

            var result = Participations
                .Where(x => x.ToString().Contains(term, StringComparison.OrdinalIgnoreCase))
                .Cast<Participation?>();
            return Task.FromResult(result);
        }
        catch (Exception ex)
        {
            Handle(ex);
            return Task.FromResult(Enumerable.Empty<Participation?>());
        }
    }
}
