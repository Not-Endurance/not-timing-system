using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Ui.Blazor.Features.Socket;
using NoTiming.Ui.Contracts.Features.Dashboard;

namespace NoTiming.Ui.Blazor.Features.Core.Dashboard;

public class DashboardContentBehind : NStatefulComponent
{
    [Inject]
    IParticipationContext Context { get; set; } = default!;

    [Inject]
    IDashboardParticipations DashboardParticipations { get; set; } = default!;

    [Inject]
    BlazorSocketService BlazorSocketService { get; set; } = default!;

    [Inject]
    IVetGateAccess VetGateAccess { get; set; } = default!;

    [Inject]
    IWatchlistService WatchlistService { get; set; } = default!;

    protected bool CanRecordVetGate => VetGateAccess.CanRecordVetGate;
    protected bool CanWatch => WatchlistService.CanWatch;
    protected bool IsSelectedWatched => Selected != null && WatchlistService.IsWatched(Selected.Id);
    protected IReadOnlyList<Participation> Watched => WatchlistService.Watched;
    protected IReadOnlyList<int> Recent => Context.RecentlyChanged;

    protected Participation? Selected
    {
        get => Context.Selected;
        set => Context.Selected = value;
    }

    protected IReadOnlyList<Participation> Participations => DashboardParticipations.Participations;

    protected override async Task OnInitializedAsync()
    {
        await Observe(Context);
        await Observe(DashboardParticipations);
        await Observe(WatchlistService);
        await Observe(VetGateAccess);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await BlazorSocketService.EnsureConnected();
        }
    }

    protected async Task ToggleWatch(int participationId)
    {
        try
        {
            await WatchlistService.Toggle(participationId);
        }
        catch (Exception ex)
        {
            Handle(ex);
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
