using NC.Safe;
using NoTiming.Application.Contracts.Socket;

namespace NoTiming.Judge.Blazor.Layout;

public class JudgeMainLayoutBehind : LayoutComponentBase
{
    [Inject]
    NEnvironment Environment { get; set; } = default!;

    [Inject]
    INoTimingSocketService SocketService { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    protected string LayoutWatermark =>
        NoTimingClientDisplayFormatter.FormatTitle(ApplicationConstants.Apps.JUDGE, Environment);

    protected async Task ReloadSafe()
    {
        try
        {
            if (SocketService.IsConnected)
            {
                await SocketService.Disconnect();
            }

            // A reload, because the services keep what they loaded for the person who was signed in before.
            Navigator.NavigateTo(JudgeRoutes.HOME, forceLoad: true);
        }
        catch (Exception ex)
        {
            SafeHelper.HandleException(ex);
        }
    }
}
