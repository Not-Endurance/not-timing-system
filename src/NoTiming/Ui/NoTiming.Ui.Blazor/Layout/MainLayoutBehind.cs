using NC.Application.Environments;
using NC.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts;
using NoTiming.Ui.Blazor.Features;
using NoTiming.Ui.Contracts.Features.Profile;

namespace NoTiming.Ui.Blazor.Layout;

public class MainLayoutBehind : NStatefulComponent
{
    [Inject]
    NEnvironment Environment { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    [Inject]
    IUiProfileContext ProfileContext { get; set; } = default!;

    protected string LayoutWatermark =>
        NoTimingClientDisplayFormatter.FormatTitle(ApplicationConstants.NO_TIMING_SYSTEM, Environment);

    protected string WelcomeName => ProfileContext.WelcomeName;

    /// <summary>The page. Blazor sets it on every layout by this name.</summary>
    [Parameter]
    public RenderFragment? Body { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await Observe(ProfileContext);
    }

    protected void OpenHomeSafe()
    {
        try
        {
            // A reload, because the services keep what they loaded for the person who signed out.
            Navigator.NavigateTo(Routes.HOME, forceLoad: true);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
