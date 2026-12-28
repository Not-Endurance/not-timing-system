using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NC.Application.HTTP;
using NC.Application.RPC;
using NC.Krud.ServiceRegistration;
using NoTiming.Application;
using NoTiming.Domain.Setup.Aggregates;
using NoTiming.Judge.Features.Account;
using NoTiming.Shared;

namespace NoTiming.Judge;

public static class NoTimingJudgeServices
{
    public static IServiceCollection AddNoTimingJudge(
        this IServiceCollection services,
        IConfiguration configuration,
        Assembly rootAssembly
    )
    {
        services
            .ConfigureNoTimingApplication(configuration, rootAssembly)
            .AddSharedCoreDomainServices()
            .ConfigureN()
            .AddRpcClient()
            .AddDomainEvents();

        services
            .ConfigureKrud()
            .RegisterAggregate<ConfigureEvent>()
            .RegisterAggregate<Athlete>()
            .RegisterAggregate<Horse>()
            .RegisterAggregate<Club>();

        // Every request and the hub connection carry the session of the person who is signed in. The client doesn't follow
        // redirects, because the cookie is set on the request itself and would be sent on to wherever a redirect points.
        services.AddTransient<AccountSessionHandler>();
        services
            .AddHttpClient(nameof(ApiClient))
            .ConfigurePrimaryHttpMessageHandler(
                () => new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }
            )
            .AddHttpMessageHandler<AccountSessionHandler>();
        services.Replace(ServiceDescriptor.Scoped<IRpcSocket, AccountSessionSocket>());

        return services.AddNoTiming(configuration);
    }
}
