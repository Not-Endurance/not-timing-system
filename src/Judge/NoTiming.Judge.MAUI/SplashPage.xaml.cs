#pragma warning disable CA1416 // Validate platform compatibility
using NoTiming.Judge.Features.Startup;

namespace NoTiming.Judge.MAUI;

public partial class SplashPage : ContentPage
{
    static readonly TimeSpan MINIMUM_DISPLAY = TimeSpan.FromSeconds(2);
    static readonly TimeSpan SERVER_TIMEOUT = TimeSpan.FromSeconds(60);
    static readonly TimeSpan RETRY_DELAY = TimeSpan.FromMilliseconds(500);

    readonly string? _awaitedServer;

    // awaitedServer: the server to wait for before the app opens, or null to open without waiting.
    public SplashPage(string? awaitedServer)
    {
        _awaitedServer = awaitedServer;
        InitializeComponent();
        Loaded += SplashPage_Loaded;
    }

    async void SplashPage_Loaded(object? sender, EventArgs e)
    {
        await Task.WhenAll(Task.Delay(MINIMUM_DISPLAY), WaitForServer());
        Microsoft.Maui.Controls.Application.Current!.MainPage = new MainPage();
    }

    // Opens the app even when the server never answers, so Judge can report the failed connection itself.
    async Task WaitForServer()
    {
        if (_awaitedServer is null)
        {
            return;
        }

        using var http = new HttpClient();
        await new ServerReadiness(http, RETRY_DELAY).WaitUntilReady(_awaitedServer, SERVER_TIMEOUT);
    }
}
#pragma warning restore CA1416 // Validate platform compatibility
