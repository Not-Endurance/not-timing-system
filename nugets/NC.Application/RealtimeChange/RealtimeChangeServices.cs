using Microsoft.Extensions.DependencyInjection;
using NC.Application.CRUD.Ports;
using NC.Application.DomainEvents;
using NC.Application.Identity;
using NC.Application.Retries;
using NC.Application.RPC;
using NC.Application.RPC.Clients;
using NC.Startup;
using NC.Structures;

namespace NC.Application.RealtimeChange;

public static class RealtimeChangeServices
{
    /// <summary>Up to three retries of a failed read, all within a minute.</summary>
    static readonly TimeSpan[] READ_RETRY_DELAYS =
    [
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(15),
        TimeSpan.FromSeconds(30),
    ];

    /// <summary>
    /// Makes an aggregate type realtime in this application: a scoped <see cref="ChangeListener{T}"/> keeps its cache
    /// current and emits <see cref="Changed{T}"/> for each state it stores, and repositories for the type that take the
    /// listener write through it. The listener reads through <see cref="IRepository{T}"/>, so the client registers the
    /// scope: the default for an event-scoped type reads only the selected event. The notice procedure is
    /// <see cref="RealtimeChangeClient.GetProcedureNameFor{T}"/>, which the server sends to as well.
    /// </summary>
    public static IServiceCollection AddRealtimeChange<T>(this IServiceCollection services)
        where T : class, IIdentifiable
    {
        AddRealtimeClient(services);
        services.AddScoped(provider => new ChangeListener<T>(
            // Resolved on each read, not here: the repository takes this listener to write through it.
            id => provider.GetRequiredService<IRepository<T>>().Read(x => x.Id == id),
            new TransientRetry(READ_RETRY_DELAYS, TransientReadFailures.IsTransient),
            () => provider.GetRequiredService<IRepository<T>>().ReadMany(),
            provider.GetRequiredService<IDomainEventDispatcher>()
        ));
        services.AddScoped(provider => provider.GetRequiredService<ChangeListener<T>>().Cache);
        services.AddScoped<IChangeRegistration>(provider => new ChangeRegistration<T>(
            provider.GetRequiredService<ChangeListener<T>>(),
            RealtimeChangeClient.GetProcedureNameFor<T>()
        ));
        return services;
    }

    /// <summary>
    /// Registers the one notice connection. It is started with the other RPC clients, and it is added once however many
    /// aggregate types register.
    /// </summary>
    static void AddRealtimeClient(IServiceCollection services)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(RealtimeChangeClient)))
        {
            return;
        }

        services.AddScoped(provider => new RealtimeChangeClient(
            provider.GetRequiredService<IRpcSocket>(),
            provider.GetRequiredService<IClientIdentity>(),
            provider.GetRequiredService<IEnumerable<IChangeRegistration>>()
        ));
        services.AddScoped<IRpcClient>(provider => provider.GetRequiredService<RealtimeChangeClient>());
        services.AddScoped<IStartupInitializer>(provider => provider.GetRequiredService<RealtimeChangeClient>());
    }
}
