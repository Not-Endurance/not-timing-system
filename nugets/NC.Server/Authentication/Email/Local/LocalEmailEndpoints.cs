using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NC.Application.HTTP;
using NC.Server.Authentication.Settings;

namespace NC.Server.Authentication.Email.Local;

internal static class LocalEmailEndpoints
{
    /// <summary>Maps the hub only for a Development server on localhost that prints its emails. Anywhere else it doesn't exist.</summary>
    public static void Map(IEndpointRouteBuilder api)
    {
        var environment = api.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var settings = api.ServiceProvider.GetRequiredService<IOptions<AuthenticationSettings>>().Value;
        if (
            environment.IsDevelopment()
            && settings.EmailProvider.Equals(nameof(EmailProviderKind.Console), StringComparison.OrdinalIgnoreCase)
            && HttpHelper.IsLoopbackUrl(settings.AppOrigin)
        )
        {
            api.MapHub<LocalEmailHub>("/local-emails");
        }
    }
}
