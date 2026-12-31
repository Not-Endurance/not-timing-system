using MudBlazor;
using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Blazor.Components.SelectEvents;
using NoTiming.Ui.Blazor.Features;
using NoTiming.Ui.Contracts.Features.Access;
using NoTiming.Ui.Contracts.Features.Profile;

namespace NoTiming.Ui.Blazor.Layout.Drawer;

public class NavMenuBehind : NStatefulComponent
{
    [Inject]
    IDialogService DialogService { get; set; } = default!;

    [Inject]
    IUiAccessContext AccessState { get; set; } = default!;

    [Inject]
    IVetGateAccess VetGateAccess { get; set; } = default!;

    [Inject]
    IUiProfileContext ProfileContext { get; set; } = default!;

    [Inject]
    INoTimingSocketService SocketService { get; set; } = default!;

    [CascadingParameter(Name = "CloseResponsiveDrawer")]
    Func<Task>? CloseResponsiveDrawer { get; set; }

    protected bool ShowSnapshots => HasActiveEvent && UiAccessPolicy.CanViewSnapshots(AccessState.AccessLevel);
    protected bool ShowVetGate => HasActiveEvent && VetGateAccess.CanRecordVetGate;
    protected bool ShowUserRoles =>
        UserRoleHierarchy.Below(UserRoleHierarchy.HighestOf(ProfileContext.User?.Roles ?? [])).Count > 0;
    protected bool ShowStaff => ShowSnapshots || ShowVetGate || ShowUserRoles;
    protected bool HasActiveEvent => SocketService.IsConnected && SocketService.Event != null;
    protected string ActiveEventTitle => SocketService.Event?.Name ?? Event_string;

    protected override async Task OnInitializedAsync()
    {
        await Observe(ProfileContext);
        await Observe(AccessState);
        await Observe(VetGateAccess);
        await Observe(SocketService);
    }

    protected async Task OpenSelectEventDialog()
    {
        try
        {
            await CloseResponsiveDrawerSafe();
            var dialog = await DialogService.ShowAsync<SelectEventDialog>(Select_event_string);
            await dialog.Result;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    async Task CloseResponsiveDrawerSafe()
    {
        if (CloseResponsiveDrawer != null)
        {
            await CloseResponsiveDrawer();
        }
    }
}
