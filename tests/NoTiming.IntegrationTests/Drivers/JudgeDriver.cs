using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NC.Application.CRUD.Ports;
using NC.Application.HTTP;
using NC.Application.RPC;
using NC.Application.RPC.Clients;
using NC.Krud.Abstractions;
using NC.Notify;
using NC.Startup;
using NoTiming.Application.Contracts;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Judge;
using NoTiming.Judge.Contracts.Features.Account;
using NoTiming.Judge.Features.Account;
using NoTiming.Storage;

namespace NoTiming.IntegrationTests.Drivers;

internal sealed class JudgeDriver : IAsyncDisposable
{
    readonly ServiceProvider _provider;
    readonly INoTimingSocketService _socketService;
    readonly IParticipationContext _participationContext;
    readonly IRepository<Participation> _participationRepository;
    readonly IOptions<NHttpSettings> _httpSettings;

    public JudgeDriver(Uri noTimingBaseUrl, string? sessionCookie = null, TimeProvider? time = null)
    {
        var configuration = DriverConfiguration.Create(
            noTimingBaseUrl,
            ApplicationConstants.JUDGE_HUB,
            "IntegrationJudge"
        );
        var services = new ServiceCollection();

        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        // Registered before AddNoTimingJudge, which only adds the system clock when none is registered.
        services.AddSingleton(time ?? TimeProvider.System);
        services.ConfigureNoTimingStorage(configuration).AddRestApiStorage();
        services.AddNoTimingJudge(configuration, typeof(NoTimingJudgeServices).Assembly);
        services.AddNotifier();
        services.AddSingleton<ISessionStorage>(new InMemorySessionStorage(sessionCookie));

        _provider = services.BuildServiceProvider();
        _socketService = _provider.GetRequiredService<INoTimingSocketService>();
        _participationContext = _provider.GetRequiredService<IParticipationContext>();
        _participationRepository = _provider.GetRequiredService<IRepository<Participation>>();
        _httpSettings = _provider.GetRequiredService<IOptions<NHttpSettings>>();
    }

    public IReadOnlyList<Participation> Participations => _participationContext.Participations;
    public IReadOnlyList<int> RecentlyChanged => _participationContext.RecentlyChanged;
    public int SelectedId => _participationContext.RequireSelected().Id;
    public bool IsConnected => _socketService.IsConnected;
    public string ParticipationRepositoryType => _participationRepository.GetType().FullName ?? "unknown";
    public string HttpBaseUrl => _httpSettings.Value.Url ?? "";

    public T GetRequiredService<T>()
        where T : notnull
    {
        return _provider.GetRequiredService<T>();
    }

    public void SelectSetupParent(object aggregate)
    {
        foreach (var setter in _provider.GetRequiredService<IEnumerable<IKrudNodeSetter>>())
        {
            setter.SetParent(aggregate);
        }
    }

    public async Task<IReadOnlyList<Participation>> ReadParticipations()
    {
        return (await _participationRepository.ReadMany()).ToArray();
    }

    public async Task Start()
    {
        // The app restores its session before it starts its services.
        await _provider.GetRequiredService<IAccountService>().Restore();
        EnsureRpcClientsInitialized();
        await _provider.Startup();
    }

    public async Task Connect(EventInformation eventInformation)
    {
        await _socketService.Connect(eventInformation);
        if (!_socketService.IsConnected)
        {
            throw new InvalidOperationException($"Judge did not connect to event {eventInformation.Id}.");
        }
    }

    public Task Disconnect()
    {
        return _socketService.IsConnected ? _socketService.Disconnect() : Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_socketService.IsConnected)
        {
            await _socketService.Disconnect();
        }

        await _provider.DisposeAsync();
    }

    void EnsureRpcClientsInitialized()
    {
        foreach (var rpcClient in _provider.GetServices<IRpcClient>())
        {
            rpcClient.RunAtStartup();
        }
    }
}

internal static class IntegrationServiceCollectionExtensions
{
    public static IServiceCollection AddNotifier(this IServiceCollection services)
    {
        services.TryAddSingleton<Notifier>();
        services.TryAddSingleton<INotifier>(provider => provider.GetRequiredService<Notifier>());
        services.TryAddSingleton<INotificationStream>(provider => provider.GetRequiredService<Notifier>());
        return services;
    }
}
