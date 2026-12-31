#pragma warning disable CA1416 // Validate platform compatibility
using NoTiming.Judge.Features.Startup;

namespace NoTiming.Judge.MAUI;

public partial class SplashPage : ContentPage
{
    static readonly TimeSpan MINIMUM_DISPLAY = TimeSpan.FromSeconds(2);
    static readonly TimeSpan SERVER_TIMEOUT = TimeSpan.FromSeconds(10);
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
        await OpenWhenReady();
    }

    async void Retry_Clicked(object? sender, EventArgs e)
    {
        await OpenWhenReady();
    }

    async Task OpenWhenReady()
    {
        ShowWaiting();
        var serverAnswer = WaitForServer();
        await Task.WhenAll(Task.Delay(MINIMUM_DISPLAY), serverAnswer);
        if (!await serverAnswer)
        {
            ShowNoAnswer();
            return;
        }

        Microsoft.Maui.Controls.Application.Current!.MainPage = new MainPage();
    }

    async Task<bool> WaitForServer()
    {
        if (_awaitedServer is null)
        {
            return true;
        }

        using var http = new HttpClient();
        return await new ServerReadiness(http, RETRY_DELAY).WaitUntilReady(_awaitedServer, SERVER_TIMEOUT);
    }

    void ShowWaiting()
    {
        Progress.IsVisible = true;
        RetryButton.IsVisible = false;
        StatusLabel.Text = _awaitedServer is null
            ? "Loading application..."
            : $"Waiting for NoTiming at {_awaitedServer}...";
    }

    void ShowNoAnswer()
    {
        Progress.IsVisible = false;
        RetryButton.IsVisible = true;
        StatusLabel.Text = $"NoTiming does not answer at {_awaitedServer}. Start NoTiming.Shell, then retry.";
    }
}
#pragma warning restore CA1416 // Validate platform compatibility
