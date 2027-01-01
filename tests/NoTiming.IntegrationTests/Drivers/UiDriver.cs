using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using NC.Application.HTTP;
using NC.Application.RealtimeChange;
using NC.Application.RPC;
using NC.Application.RPC.Clients;
using NC.Blazor.Client.Authentication.Services;
using NC.Blazor.Client.Browser;
using NC.Startup;
using NoTiming.Application.Contracts;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Watcher;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Storage;
using NoTiming.Ui.Application;
using NoTiming.Ui.Application.Features.Core.Dashboard;
using NoTiming.Ui.Contracts.Features.Access;

namespace NoTiming.IntegrationTests.Drivers;

internal sealed class UiDriver : IAsyncDisposable
{
    // The hosts a deployed Ui leaves unset, so the Ui works out the origin it calls from its own address.
    static readonly IEnumerable<KeyValuePair<string, string?>> UnpinnedHosts =
    [
        new($"{nameof(NHttpSettings)}:{nameof(NHttpSettings.Host)}", null),
        new($"{nameof(RpcSettings)}:{nameof(RpcSettings.Host)}", null),
    ];

    readonly ServiceProvider _provider;
    readonly INoTimingSocketService _socketService;
    readonly IParticipationContext _participationContext;
    readonly ChangeListener<Participation> _changes;
    readonly IUiAccessContext _accessContext;
    readonly string _clientName;

    /// <param name="sessionCookie">
    /// The signed-in person's session cookie, as <see cref="NoTimingIntegrationFixture.SignInAsync"/> returns it. Null
    /// makes the driver an anonymous visitor.
    /// </param>
    /// <param name="uiBaseAddress">
    /// The address the Ui is served from when it is not the host, for example <c>https://host/ui/</c>. A deployed Ui sets no
    /// host in its configuration, so the driver sets none either and the Ui calls the origin it is served from. Null makes
    /// the host the Ui's address too.
    /// </param>
    /// <param name="time">
    /// The clock the Ui reads. Null uses the system clock. Pass the same clock as the judge and the test's expectations so
    /// they agree on what is started, late and due.
    /// </param>
    /// <param name="browser">
    /// The browser the Ui runs in. Null is a new browser. Pass the one of an earlier driver to reload its page.
    /// </param>
    public UiDriver(
        Uri noTimingBaseUrl,
        string? sessionCookie,
        string clientName,
        Uri? uiBaseAddress = null,
        TimeProvider? time = null,
        IBrowserLocalStorage? browser = null
    )
    {
        _clientName = clientName;
        var configuration = DriverConfiguration.Create(
            noTimingBaseUrl,
            ApplicationConstants.WITNESS_HUB,
            clientName,
            uiBaseAddress == null ? null : UnpinnedHosts
        );
        var services = new ServiceCollection();

        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        // Registered before AddNoTimingUiApplication, which only adds the system clock when none is registered.
        services.AddSingleton(time ?? TimeProvider.System);
        services.ConfigureNoTimingStorage(configuration).AddRestApiStorage();
        services.AddNoTimingUiApplication(
            configuration,
            (uiBaseAddress ?? noTimingBaseUrl).ToString().TrimEnd('/'),
            typeof(NoTimingUiApplicationServices).Assembly
        );
        // The browser's signed-in state, read from the server's profile route with the same provider the Ui uses.
        services.AddScoped<AuthenticationStateProvider, SessionAuthenticationStateProvider>();
        if (sessionCookie != null)
        {
            services
                .AddHttpClient(nameof(ApiClient))
                .AddHttpMessageHandler(() => new SessionCookieHandler(sessionCookie));
            services.Replace(
                ServiceDescriptor.Scoped<IRpcSocket>(provider =>
                    ActivatorUtilities.CreateInstance<SessionCookieSocket>(provider, noTimingBaseUrl, sessionCookie)
                )
            );
        }

        services.Replace(ServiceDescriptor.Singleton(browser ?? new InMemoryBrowserStorage()));

        _provider = services.BuildServiceProvider();
        _socketService = _provider.GetRequiredService<INoTimingSocketService>();
        _participationContext = _provider.GetRequiredService<IParticipationContext>();
        _changes = _provider.GetRequiredService<ChangeListener<Participation>>();
        _accessContext = _provider.GetRequiredService<IUiAccessContext>();
    }

    public UiAccessLevel AccessLevel => _accessContext.AccessLevel;

    public T GetRequiredService<T>()
        where T : notnull
    {
        return _provider.GetRequiredService<T>();
    }

    public Task Start()
    {
        EnsureRpcClientsInitialized();
        return _provider.Startup();
    }

    public async Task Publish(SnapshotGroup snapshotGroup)
    {
        await _provider.GetRequiredService<IParticipationRepository>().ApplySnapshots(snapshotGroup);
    }

    public async Task Connect(EventInformation eventInformation)
    {
        await _socketService.Connect(eventInformation);
        if (!_socketService.IsConnected)
        {
            throw new InvalidOperationException($"Ui '{_clientName}' did not connect to event {eventInformation.Id}.");
        }
    }

    public Task Disconnect()
    {
        return _socketService.IsConnected ? _socketService.Disconnect() : Task.CompletedTask;
    }

    public async Task<Participation> WaitForParticipation(
        int participationNumber,
        Func<Participation, bool> predicate,
        TimeSpan timeout
    )
    {
        // Reads the realtime cache, which holds completed participations too. The participation context lists only the
        // ones still to be started, so a completed participation could never be observed through it.
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            var participation = _changes.Cache.FirstOrDefault(x => x.Combination.Number == participationNumber);
            if (participation != null && predicate(participation))
            {
                return participation;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Ui did not observe participation #{participationNumber} before timeout.");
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
