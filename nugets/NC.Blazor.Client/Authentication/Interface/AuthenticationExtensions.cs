using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NC.Application.Authentication.User;
using NC.Application.Configurations;
using NC.Application.HTTP;
using NC.Application.RPC;
using NC.Blazor.Client.Authentication.Passkeys;
using NC.Blazor.Client.Authentication.Services;
using NC.Blazor.Client.Authentication.Stored;
using NC.Blazor.Client.Browser;

namespace NC.Blazor.Client.Authentication.Interface;

public static class AuthenticationExtensions
{
    /// <summary>
    /// Sign-in for any client app. The signed-in state comes from the server's session cookie, which a browser keeps by
    /// itself. An app without a browser adds <see cref="AddNStoredSession"/> as well.
    /// </summary>
    public static IServiceCollection AddNClientAuthentication(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddAuthorizationCore();
        services.AddScoped<SessionAuthenticationStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<SessionAuthenticationStateProvider>()
        );
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IPasskeyService, PasskeyService>();

        // Every write the app makes carries the header the server's state-change guard requires.
        services.AddTransient<RequestGuardHandler>();
        services.AddHttpClient(nameof(ApiClient)).AddHttpMessageHandler<RequestGuardHandler>();

        return services.AddTransient<IBrowserLocalStorage, BrowserLocalStorage>();
    }

    /// <summary>
    /// Keeps the session cookie for an app that has no browser to do it, and sends it with every request and with the hub
    /// connection. The app registers an <see cref="ISessionStorage"/> for its platform. Call it after the RPC client is
    /// registered, because it replaces the socket.
    /// </summary>
    public static IServiceCollection AddNStoredSession(this IServiceCollection services)
    {
        services.AddSingleton<StoredSession>();
        services.AddSingleton<IStoredSession>(provider => provider.GetRequiredService<StoredSession>());
        services.AddTransient<StoredSessionHandler>();
        // The client doesn't follow redirects, because the cookie is set on the request itself and would be sent on to
        // wherever a redirect points.
        services
            .AddHttpClient(nameof(ApiClient))
            .ConfigurePrimaryHttpMessageHandler(
                () => new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }
            )
            .AddHttpMessageHandler<StoredSessionHandler>();
        return services.Replace(ServiceDescriptor.Scoped<IRpcSocket, StoredSessionSocket>());
    }
}
