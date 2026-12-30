using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Account;
using NoTiming.Domain.Aggregates;
using NoTiming.Ui.Contracts.Features.Profile;

namespace NoTiming.Ui.Blazor.Features.Authentication;

public class RegisterContentBehind : NStatefulComponent
{
    [Inject]
    IUiProfileContext ProfileContext { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    protected Country? SelectedCountry { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        await Observe(ProfileContext);
    }

    protected async Task<IEnumerable<Country?>> SearchCountriesSafe(string term, CancellationToken ct)
    {
        return (await ProfileContext.SearchCountries(term, ct)).Cast<Country?>();
    }

    protected void SelectCountry(NoTimingProfile profile, Country? country)
    {
        SelectedCountry = country;
        profile.CountryIsoCode = country?.IsoCode ?? string.Empty;
    }

    protected void OpenHome()
    {
        // A reload, because the services keep what they loaded for the anonymous visitor.
        Navigator.NavigateTo(Routes.HOME, forceLoad: true);
    }
}
