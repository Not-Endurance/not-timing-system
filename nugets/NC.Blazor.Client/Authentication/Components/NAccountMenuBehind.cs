using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NC.Blazor.Client.Authentication.Interface;
using NC.Blazor.Components.Abstractions;
using static NC.Localization.NStrings;

namespace NC.Blazor.Client.Authentication.Components;

/// <summary>The signed-in person's menu, with the app's own links and sign-out. A visitor gets a sign-in button instead.</summary>
public class NAccountMenuBehind : NComponent
{
    ClaimsPrincipal? _user;

    [Inject]
    IAccountService Account { get; set; } = default!;

    [Inject]
    AuthenticationStateProvider Authentication { get; set; } = default!;

    [Inject]
    IServiceProvider Services { get; set; } = default!;

    [CascadingParameter(Name = "CloseResponsiveDrawer")]
    Func<Task>? CloseResponsiveDrawer { get; set; }

    protected bool IsLoaded { get; private set; }

    /// <summary>
    /// When the server can't be asked who is signed in, a session the app itself keeps is the answer, so the person can still
    /// sign out.
    /// </summary>
    protected bool IsSignedIn =>
        _user == null
            ? Services.GetService<IStoredSession>()?.IsSignedIn == true
            : _user.Identity?.IsAuthenticated == true;

    protected string Label =>
        FirstNonEmpty(Name, _user?.FindFirst(ClaimTypes.GivenName)?.Value, _user?.Identity?.Name) ?? Account_string;

    /// <summary>The page the sign-in button opens, unless the app handles the button itself.</summary>
    protected string? SignInPage => OnSignIn.HasDelegate ? null : AuthenticationContents.AUTHENTICATION;

    /// <summary>The name to show. Without it, the menu shows the name the session has.</summary>
    [Parameter]
    public string? Name { get; set; }

    /// <summary>The app's own links, shown first.</summary>
    [Parameter]
    public RenderFragment? Items { get; set; }

    /// <summary>Whether the app can use passkeys. If it can, the menu links to them.</summary>
    [Parameter]
    public bool IsPasskeySupported { get; set; }

    /// <summary>Called when a visitor presses the sign-in button. Without it, the button opens the sign-in page.</summary>
    [Parameter]
    public EventCallback OnSignIn { get; set; }

    /// <summary>Called once the person is signed out.</summary>
    [Parameter]
    public EventCallback OnSignedOut { get; set; }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            // An app that keeps its own session knows without asking that nobody is signed in.
            if (Services.GetService<IStoredSession>()?.IsSignedIn != false)
            {
                _user = (await Authentication.GetAuthenticationStateAsync()).User;
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }

        IsLoaded = true;
    }

    protected async Task SignInSafe()
    {
        try
        {
            // On a narrow screen the side panel covers the form.
            if (CloseResponsiveDrawer != null)
            {
                await CloseResponsiveDrawer();
            }

            await OnSignIn.InvokeAsync();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task SignOutSafe()
    {
        try
        {
            await Account.SignOut();
            await OnSignedOut.InvokeAsync();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    static string? FirstNonEmpty(params string?[] values)
    {
        return values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
    }
}
