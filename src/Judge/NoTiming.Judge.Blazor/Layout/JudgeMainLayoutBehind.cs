using Microsoft.Extensions.Localization;
using NC.Blazor.Client.Authentication.Interface;
using NC.Localization;
using NC.Notify;
using NC.Safe;
using NoTiming.Application.Contracts.Socket;

namespace NoTiming.Judge.Blazor.Layout;

/// <summary>
/// Shows the app to a signed-in person and the sign-in form to anyone else. The app's own layout starts its services when it
/// first renders, so nothing is requested or connected before sign-in.
/// </summary>
public class JudgeMainLayoutBehind : LayoutComponentBase, IDisposable
{
    bool _isDisposed;

    [Inject]
    NEnvironment Environment { get; set; } = default!;

    [Inject]
    IStoredSession Session { get; set; } = default!;

    [Inject]
    INoTimingSocketService SocketService { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    [Inject]
    IStringLocalizer? StringLocalizer { get; set; }

    [Inject]
    INotifier Notifier { get; set; } = default!;

    protected bool IsRestored { get; private set; }

    protected bool IsSignedIn => IsRestored && Session.IsSignedIn;

    protected string LayoutWatermark =>
        NoTimingClientDisplayFormatter.FormatTitle(ApplicationConstants.Apps.JUDGE, Environment);

    protected override void OnInitialized()
    {
        // The sign-in form is shown without the app's layout, which otherwise sets these.
        LocalizationHelper.Configure(StringLocalizer);
        NotificationHelper.Configure(Notifier);
    }

    protected override async Task OnInitializedAsync()
    {
        await Session.Restore();
        if (_isDisposed)
        {
            return;
        }

        Session.Changed += HandleSessionChanged;
        IsRestored = true;
    }

    public void Dispose()
    {
        _isDisposed = true;
        Session.Changed -= HandleSessionChanged;
        GC.SuppressFinalize(this);
    }

    async void HandleSessionChanged()
    {
        try
        {
            await InvokeAsync(async () =>
            {
                if (SocketService.IsConnected)
                {
                    await SocketService.Disconnect();
                }

                // A reload, because the services keep what they loaded for the person who was signed in before.
                Navigator.NavigateTo(JudgeRoutes.HOME, forceLoad: true);
            });
        }
        catch (Exception ex)
        {
            SafeHelper.HandleException(ex);
        }
    }
}
