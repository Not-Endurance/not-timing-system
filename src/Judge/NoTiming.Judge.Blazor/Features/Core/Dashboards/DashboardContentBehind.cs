using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Socket;

namespace NoTiming.Judge.Blazor.Features.Core.Dashboards;

public class DashboardContentBehind : NStatefulComponent
{
    protected bool HasActiveEvent => SocketService.Event != null;
    protected bool RenderVetData { get; set; } = true;

    [Inject]
    protected INoTimingSocketService SocketService { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        await Observe(SocketService);
    }
}
