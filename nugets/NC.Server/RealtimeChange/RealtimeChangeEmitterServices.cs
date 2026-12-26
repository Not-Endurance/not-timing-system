using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NC.Application.Outbox;
using NC.Storage.Mongo;

namespace NC.Server.RealtimeChange;

public static class RealtimeChangeEmitterServices
{
    /// <summary>
    /// Starts an emitter that sends the pending notices of one outbox collection to the hubs mapped with
    /// <see cref="MapRealtimeHub{THub}"/>.
    /// </summary>
    public static IServiceCollection AddRealtimeChangeEmitter<TDocument>(
        this IServiceCollection services,
        string database,
        string collection
    )
        where TDocument : class, IOutbox
    {
        services.TryAddSingleton<RealtimeHubs>();
        services.AddSingleton<IHostedService>(sp => new RealtimeChangeEmitter<TDocument>(
            sp.GetRequiredService<IMongoContext>(),
            database,
            collection,
            sp.GetRequiredService<RealtimeHubs>(),
            sp.GetRequiredService<ILogger<RealtimeChangeEmitter<TDocument>>>()
        ));
        return services;
    }

    /// <summary>
    /// Maps a hub at <paramref name="path"/> and adds it to the hubs that notices are sent to. A hub that is not mapped
    /// with this method receives no notices.
    /// </summary>
    public static HubEndpointConventionBuilder MapRealtimeHub<THub>(this IEndpointRouteBuilder endpoints, string path)
        where THub : Hub
    {
        var hub = endpoints.ServiceProvider.GetRequiredService<IHubContext<THub>>();
        endpoints
            .ServiceProvider.GetRequiredService<RealtimeHubs>()
            .Add((group, procedure, notice) => hub.Clients.Group(group).SendAsync(procedure, notice));
        return endpoints.MapHub<THub>(path);
    }
}
