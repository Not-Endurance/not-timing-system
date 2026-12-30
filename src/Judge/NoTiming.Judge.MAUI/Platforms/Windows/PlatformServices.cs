using Microsoft.Extensions.Configuration;
using NC.Blazor.Client.Authentication.Interface;

namespace NoTiming.Judge.MAUI.Platforms.Windows;

public static class PlatformServices
{
    public static IServiceCollection AddMauiPlatformServices(this IServiceCollection services, IConfiguration _)
    {
        services.AddMauiBlazorWebView();
        return services.AddBlazorWebViewDeveloperTools();
    }

    /// <summary>
    /// A desktop app has no browser to keep the session cookie, so it keeps its own, in <see cref="Services.SecureSessionStorage"/>.
    /// Call it after the app's own services, because it replaces their hub connection.
    /// </summary>
    public static IServiceCollection AddMauiSession(this IServiceCollection services)
    {
        return services.AddNStoredSession();
    }
}
