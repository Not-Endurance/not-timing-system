#pragma warning disable CA1416 // Validate platform compatibility
using Microsoft.Extensions.Options;
using NC.Application.Environments;
using NC.Application.RPC;
using NoTiming.Judge.MAUI.Platforms.Services;

namespace NoTiming.Judge.MAUI;

public partial class App : Microsoft.Maui.Controls.Application
{
    public App(
        IMauiProcessService mauiProcessService,
        NEnvironment environment,
        IOptions<RpcSettings> rpcSettings
    )
    {
        InitializeComponent();
        mauiProcessService.SetAppName("NTS Judge");

        // A deployed server is already running. Only a local one may still be starting.
        var isLocalServer = environment.Environment == NEnvionmentNames.DEVELOPMENT;
        MainPage = new SplashPage(isLocalServer ? rpcSettings.Value.Host : null);
    }
}
#pragma warning restore CA1416 // Validate platform compatibility
