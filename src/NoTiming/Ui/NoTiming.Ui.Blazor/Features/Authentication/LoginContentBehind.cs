using NC.Blazor.Components.Abstractions;

namespace NoTiming.Ui.Blazor.Features.Authentication;

public class LoginContentBehind : NComponent
{
    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    protected void OpenHome()
    {
        // A reload, because the services keep what they loaded for the anonymous visitor.
        Navigator.NavigateTo(Routes.HOME, forceLoad: true);
    }

    protected void OpenRegister()
    {
        Navigator.NavigateTo(Routes.REGISTER_PAGE);
    }
}
