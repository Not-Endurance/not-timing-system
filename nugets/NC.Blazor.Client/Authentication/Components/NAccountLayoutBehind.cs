using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using NC.Blazor.Client.Authentication.Interface;
using NC.Blazor.Components.Abstractions;

namespace NC.Blazor.Client.Authentication.Components;

/// <summary>The app's layout, with the account menu at the top of the side panel.</summary>
public class NAccountLayoutBehind : NComponent
{
    bool _isDisposed;
    IStoredSession? _session;

    [Inject]
    IServiceProvider Services { get; set; } = default!;

    protected bool IsReady { get; private set; }

    /// <summary>
    /// Whether the sign-in form is shown in place of the app. It is decided once, because the app reloads when its session
    /// changes.
    /// </summary>
    protected bool IsAppHeld { get; private set; }

    /// <summary>A new number gives a new form, at its first step.</summary>
    protected int SignInAttempt { get; private set; }

    /// <summary>The form is already on the page while the app is held back, so the button starts it again.</summary>
    protected EventCallback SignInRequested => IsAppHeld ? EventCallback.Factory.Create(this, RestartSignIn) : default;

    /// <summary>The title in the top bar.</summary>
    [Parameter, EditorRequired]
    public string Watermark { get; set; } = default!;

    /// <summary>The app's own links, below the account menu.</summary>
    [Parameter]
    public RenderFragment? Drawer { get; set; }

    /// <summary>The page.</summary>
    [Parameter]
    public RenderFragment? Content { get; set; }

    /// <summary>The name to show in the account menu. Without it, the menu shows the name the session has.</summary>
    [Parameter]
    public string? AccountName { get; set; }

    /// <summary>The app's own links in the account menu.</summary>
    [Parameter]
    public RenderFragment? AccountItems { get; set; }

    /// <summary>Whether the app can use passkeys.</summary>
    [Parameter]
    public bool IsPasskeySupported { get; set; }

    /// <summary>
    /// Whether the app is only for signed-in people. Until there is a session, its links, pages and startup services are held
    /// back and the sign-in form is shown. It needs <see cref="AuthenticationExtensions.AddNStoredSession"/>.
    /// </summary>
    [Parameter]
    public bool IsSignInRequired { get; set; }

    /// <summary>
    /// Called after the person signs out. When <see cref="IsSignInRequired"/> is set, it is also called after a sign-in, and
    /// when the server ends the session. The app has to reload, because its services keep what they loaded before.
    /// </summary>
    [Parameter]
    public EventCallback OnSessionChanged { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (IsSignInRequired)
        {
            var session = Services.GetRequiredService<IStoredSession>();
            await session.Restore();
            if (_isDisposed)
            {
                return;
            }

            _session = session;
            _session.Changed += HandleSessionChanged;
            IsAppHeld = !_session.IsSignedIn;
        }

        IsReady = true;
    }

    protected async Task HandleSignedOutSafe()
    {
        try
        {
            // A stored session reports its own end.
            if (_session == null)
            {
                await OnSessionChanged.InvokeAsync();
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    public override void Dispose()
    {
        _isDisposed = true;
        if (_session != null)
        {
            _session.Changed -= HandleSessionChanged;
        }

        base.Dispose();
        GC.SuppressFinalize(this);
    }

    void RestartSignIn()
    {
        SignInAttempt++;
    }

    async void HandleSessionChanged()
    {
        try
        {
            await InvokeAsync(OnSessionChanged.InvokeAsync);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
