using NoTiming.Ui.Contracts.Features.Access;

namespace NoTiming.Ui.Blazor.Features;

public static class UiAccessPolicy
{
    public static bool CanViewSnapshots(UiAccessLevel accessLevel)
    {
        return accessLevel == UiAccessLevel.Official;
    }

    public static string ResolveHomeRoute(UiAccessLevel accessLevel)
    {
        return accessLevel switch
        {
            UiAccessLevel.Official => Routes.SNAPSHOT_PAGE,
            UiAccessLevel.VeterinaryWriter => Routes.VET_GATE_PAGE,
            _ => Routes.PERFORMANCE_PAGE,
        };
    }

    public static bool ShouldRedirectFromSnapshots(UiAccessLevel accessLevel)
    {
        return accessLevel is UiAccessLevel.Participant or UiAccessLevel.VeterinaryWriter;
    }

    public static string ResolveSnapshotFallbackRoute()
    {
        return Routes.PERFORMANCE_PAGE;
    }
}
