using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using NC.Blazor.Client.Authentication;
using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Account;
using NoTiming.Blazor.Components.Authentication;
using NoTiming.Domain.Aggregates;
using NoTiming.Ui.Contracts.Features.Account;
using NoTiming.Ui.Contracts.Features.Profile;

namespace NoTiming.Ui.Blazor.Features.Authentication;

public class RegisterContentBehind : NStatefulComponent
{
    [Inject]
    IUiAccountService Account { get; set; } = default!;

    [Inject]
    IUiProfileContext ProfileContext { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    [Inject]
    IUiPasskeyService Passkeys { get; set; } = default!;

    [Inject]
    IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    IDialogService DialogService { get; set; } = default!;

    protected string Email { get; set; } = string.Empty;

    protected string GivenName { get; set; } = string.Empty;

    protected string Surname { get; set; } = string.Empty;

    protected Country? SelectedCountry { get; set; }

    protected string Website { get; set; } = string.Empty;

    protected string Code { get; set; } = string.Empty;

    protected bool CodeSent { get; private set; }

    protected string? Message { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        await Observe(ProfileContext);
    }

    protected async Task<IEnumerable<Country?>> SearchCountriesSafe(string term, CancellationToken ct)
    {
        return (await ProfileContext.SearchCountries(term, ct)).Cast<Country?>();
    }

    protected void OpenLogin()
    {
        Navigator.NavigateTo(AuthenticationContents.AUTHENTICATION);
    }

    protected async Task RegisterSafe()
    {
        Message = null;
        try
        {
            await Account.RequestRegistrationCodeAsync(
                new RegistrationRequest
                {
                    Email = Email,
                    GivenName = GivenName,
                    Surname = Surname,
                    Profile = new NoTimingProfile { CountryIsoCode = SelectedCountry?.IsoCode ?? string.Empty },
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
            await Account.VerifyCodeAsync(Email, Code);
            await OfferPasskeyAsync();
            // A reload, because the services keep what they loaded for the anonymous visitor.
            Navigator.NavigateTo(Routes.HOME, forceLoad: true);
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

    async Task OfferPasskeyAsync()
    {
        try
        {
            await PasskeyPrompt.OfferIfNoneAsync(Passkeys, JavaScript, DialogService);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
