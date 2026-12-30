using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using NC.Blazor.Client.Authentication.Interface;
using NC.Blazor.Client.Authentication.Models;
using NC.Blazor.Client.Authentication.Passkeys;
using NC.Blazor.Client.Authentication.Services;
using NC.Blazor.Components.Abstractions;

namespace NC.Blazor.Client.Authentication.Components;

/// <summary>Creates an account and signs the person in: first their details, then the code sent to their email.</summary>
/// <typeparam name="TProfile">The profile the app keeps with each user.</typeparam>
public class NRegisterBehind<TProfile> : NComponent
    where TProfile : class, new()
{
    [Inject]
    IAccountService Account { get; set; } = default!;

    [Inject]
    IPasskeyService Passkeys { get; set; } = default!;

    [Inject]
    IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    IDialogService DialogService { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    protected string Email { get; set; } = string.Empty;

    protected string GivenName { get; set; } = string.Empty;

    protected string Surname { get; set; } = string.Empty;

    protected TProfile Profile { get; } = new();

    protected string Website { get; set; } = string.Empty;

    protected string Code { get; set; } = string.Empty;

    protected bool CodeSent { get; private set; }

    protected string? Message { get; private set; }

    /// <summary>The inputs for the app's own profile fields. They write to the profile they are given.</summary>
    [Parameter]
    public RenderFragment<TProfile>? ProfileFields { get; set; }

    /// <summary>Whether the app can use passkeys. If it can, the component offers to add one after registration.</summary>
    [Parameter]
    public bool IsPasskeySupported { get; set; }

    /// <summary>Called once the account exists and the person is signed in.</summary>
    [Parameter]
    public EventCallback OnRegistered { get; set; }

    protected void OpenSignIn()
    {
        Navigator.NavigateTo(AuthenticationContents.AUTHENTICATION);
    }

    protected async Task RegisterSafe()
    {
        Message = null;
        try
        {
            await Account.RequestRegistrationCode(
                new RegistrationRequest<TProfile>
                {
                    Email = Email,
                    GivenName = GivenName,
                    Surname = Surname,
                    Profile = Profile,
                    Website = Website,
                }
            );
            CodeSent = true;
        }
        catch (Exception ex) when (AccountMessages.For(ex) is { } message)
        {
            Message = message;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task VerifySafe()
    {
        Message = null;
        try
        {
            await Account.VerifyCode(Email, Code.Trim());
            await OfferPasskeySafe();
            await OnRegistered.InvokeAsync();
        }
        catch (Exception ex) when (AccountMessages.For(ex) is { } message)
        {
            Message = message;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    async Task OfferPasskeySafe()
    {
        if (!IsPasskeySupported)
        {
            return;
        }

        try
        {
            await PasskeyPrompt.OfferIfNone(Passkeys, JavaScript, DialogService);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
