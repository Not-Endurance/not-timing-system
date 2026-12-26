using Microsoft.Extensions.DependencyInjection;
using NC.Application.Retries;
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
    /// Registers a scoped <see cref="ChangeListener{T}"/>. <paramref name="fetch"/> resolves the fetch-by-Id for the
    /// scope, such as the event, so the listener never reads outside it.
    /// </summary>
    public static IServiceCollection AddChangeListener<T>(
        this IServiceCollection services,
        Func<IServiceProvider, Func<int, Task<T?>>> fetch
    )
        where T : class, IIdentifiable
    {
        services.AddScoped(provider => new ChangeListener<T>(
            fetch(provider),
            new TransientRetry(READ_RETRY_DELAYS, TransientReadFailures.IsTransient)
        ));
        return services;
    }
}
