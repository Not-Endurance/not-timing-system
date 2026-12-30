using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using NC.Application.CRUD.Ports;
using NC.Blazor.Client.Authentication.Interface;
using NC.Blazor.Client.Authentication.Passkeys;
using NC.Blazor.Client.Authentication.Services;
using NC.Blazor.Components.Abstractions;
using static NC.Localization.NStrings;

namespace NC.Blazor.Client.Authentication.Components;

/// <summary>Signs a person in with a passkey, where the app supports them, or with a code sent to their email.</summary>
public class NSignInBehind : NComponent
{
    [Inject]
    IAccountService Account { get; set; } = default!;

    [Inject]
    IPasskeyService Passkeys { get; set; } = default!;

    [Inject]
    IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    IDialogService DialogService { get; set; } = default!;

    protected SignInStep FirstStep => IsPasskeySupported ? SignInStep.Method : SignInStep.Email;

    protected SignInStep Step { get; private set; }

    protected string Email { get; set; } = string.Empty;

    protected string Code { get; set; } = string.Empty;

    protected string? Message { get; private set; }

    /// <summary>
    /// Whether the app can use passkeys. It offers them at sign-in, and offers to add one after a sign-in with a code. The
    /// browser may still not support them, which the component checks by itself.
    /// </summary>
    [Parameter]
    public bool IsPasskeySupported { get; set; }

    /// <summary>Called once the person is signed in.</summary>
    [Parameter]
    public EventCallback OnSignedIn { get; set; }

    /// <summary>Called when the person wants a new account. Without it, the component doesn't offer one.</summary>
    [Parameter]
    public EventCallback OnRegister { get; set; }

    protected override void OnInitialized()
    {
        Step = FirstStep;
    }

    protected void ChooseCode()
    {
        MoveTo(SignInStep.Email);
    }

    protected void GoBack()
    {
        MoveTo(Step == SignInStep.Code ? SignInStep.Email : FirstStep);
    }

    protected async Task RegisterSafe()
    {
        try
        {
            await OnRegister.InvokeAsync();
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task SignInWithPasskeySafe()
    {
        Message = null;
        try
        {
            if (!await PasskeyCeremony.IsSupported(JavaScript))
            {
                Message = Browser_cannot_use_passkeys_sign_in_with_code_string;
                return;
            }

            var options = await Passkeys.SignInOptions();
            var credential = await PasskeyCeremony.Get(JavaScript, options);
            await Passkeys.SignIn(credential);
            await OnSignedIn.InvokeAsync();
        }
        catch (JSException)
        {
            Message = Passkey_not_used_string;
        }
        catch (UnauthorizedException)
        {
            Message = Passkey_not_accepted_string;
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }

    protected async Task SendCodeSafe()
    {
        Message = null;
        try
        {
            await Account.RequestSignInCode(Email);
            MoveTo(SignInStep.Code);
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
            await OnSignedIn.InvokeAsync();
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

    void MoveTo(SignInStep step)
    {
        Step = step;
        Code = string.Empty;
        Message = null;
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
