using NC.Application.CRUD.Ports;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Ui.Contracts.Features.Dashboard;
using NoTiming.Ui.Contracts.Features.Snapshots;

namespace NoTiming.IntegrationTests;

/// <summary>A signed-in person watches participations of the current event, on any of their devices.</summary>
public sealed class WatchlistTests : IClassFixture<NoTimingIntegrationFixture>
{
    static readonly IntegrationUser PERSON = new("watcher@integration.test", "watcher", "Watching Person");
    static readonly TimeSpan TIMEOUT = TimeSpan.FromSeconds(30);

    readonly NoTimingIntegrationFixture _fixture;

    public WatchlistTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Toggle_WhenItIsTheFirstThingThePersonStores_ShouldSurviveAReconnectInNumberOrder()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, _) = await Seed(api, 7201, 13, 11, 12);
        await using (var ui = await Open(@event))
        {
            await ui.GetRequiredService<IWatchlistService>().Toggle(IdOf(7201, 13));
            await ui.GetRequiredService<IWatchlistService>().Toggle(IdOf(7201, 11));
        }

        await using var reopened = await Open(@event);

        var watchlist = reopened.GetRequiredService<IWatchlistService>();
        Assert.True(watchlist.CanWatch);
        Assert.Equal([11, 13], watchlist.Watched.Select(x => x.Combination.Number));
    }

    [Fact]
    public async Task Toggle_WhenTheParticipationIsWatched_ShouldStopWatchingIt()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, _) = await Seed(api, 7202, 11, 12);
        await using var ui = await Open(@event);
        var watchlist = ui.GetRequiredService<IWatchlistService>();
        await watchlist.Toggle(IdOf(7202, 11));
        await watchlist.Toggle(IdOf(7202, 12));

        await watchlist.Toggle(IdOf(7202, 11));

        Assert.False(watchlist.IsWatched(IdOf(7202, 11)));
        Assert.Equal([IdOf(7202, 12)], await StoredWatches(ui));
    }

    [Fact]
    public async Task Toggle_WhenAnotherDeviceCapturesMeanwhile_ShouldStoreEverythingFromBoth()
    {
        using var api = new NoTimingApiDriver(_fixture);
        int[] numbers = [11, 12, 13, 14, 15];
        var (@event, _) = await Seed(api, 7203, numbers);
        await using var capturing = await Open(@event);
        await using var watching = await Open(@event);
        var snapshots = capturing.GetRequiredService<ISnapshotService>();
        await snapshots.Load();

        var watch = Task.Run(async () =>
        {
            foreach (var number in numbers)
            {
                await watching.GetRequiredService<IWatchlistService>().Toggle(IdOf(7203, number));
            }

            await watching.GetRequiredService<IWatchlistService>().Toggle(IdOf(7203, 11));
        });
        foreach (var number in numbers)
        {
            snapshots.SelectForSnapshot(snapshots.Participations.Single(x => x.Combination.Number == number));
            snapshots.UpdateTimestamp(
                snapshots.Snapshots.Single(x => x.Number == number),
                new Timestamp($"11:00:{number}")
            );
            await Task.Delay(5);
        }

        await watch;
        await WaitFor(() => snapshots.UnsavedCount == 0, "store every captured time");

        var state = (await ReadState(capturing))!;
        Assert.Equal(numbers.Select(x => $"11:00:{x}"), state.SnapshotSelections.Select(x => x.Timestamp).Order());
        Assert.Equal(numbers.Skip(1).Select(x => IdOf(7203, x)), state.WatchedParticipationIds.Order());
    }

    [Fact]
    public async Task Watched_WhenThePersonOpensAnotherEvent_ShouldShowOnlyThatEventsParticipations()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (first, _) = await Seed(api, 7204, 11);
        var (second, _) = await Seed(api, 7205, 11);
        await using var ui = await Open(first);
        var watchlist = ui.GetRequiredService<IWatchlistService>();
        await watchlist.Toggle(IdOf(7204, 11));

        await ui.Connect(second);
        var inSecond = watchlist.Watched.Count;
        await ui.Connect(first);

        Assert.Equal(0, inSecond);
        Assert.Equal([IdOf(7204, 11)], watchlist.Watched.Select(x => x.Id));
    }

    [Fact]
    public async Task Watched_WhenTheEventIsLeft_ShouldBeEmpty()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, _) = await Seed(api, 7206, 11);
        await using var ui = await Open(@event);
        var watchlist = ui.GetRequiredService<IWatchlistService>();
        await watchlist.Toggle(IdOf(7206, 11));

        await ui.Disconnect();

        Assert.Empty(watchlist.Watched);
        Assert.False(watchlist.CanWatch);
    }

    [Fact]
    public async Task Watched_WhenTheEventWasReset_ShouldBeEmpty()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, _) = await Seed(api, 7212, 11);
        await using var ui = await Open(@event);
        await ui.GetRequiredService<IWatchlistService>().Toggle(IdOf(7212, 11));

        await api.ResetEvent(7212);

        Assert.Empty(await StoredWatches(ui));
    }

    [Fact]
    public async Task Watched_WhenAParticipationArrives_ShouldShowItsNewState()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7207, 11);
        await api.Create(IntegrationPayloadFactory.Official(7207, userId, id: 16207));
        await using var ui = await Open(@event);
        await using var official = await Open(@event);
        var watchlist = ui.GetRequiredService<IWatchlistService>();
        await watchlist.Toggle(IdOf(7207, 11));

        await official.Publish(
            new SnapshotGroup([new Snapshot(11, "Rider", null, new Timestamp("11:00:01"))], SnapshotType.Arrive)
        );

        await WaitFor(
            () => watchlist.Watched.Single().Phases.Current.ArriveTime?.ToString() == "11:00:01",
            "follow the watched participation"
        );
    }

    [Fact]
    public async Task Toggle_WhenNobodyIsSignedIn_ShouldWatchNothing()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, _) = await Seed(api, 7208, 11);
        await using var visitor = await Open(@event, isSignedIn: false);
        var watchlist = visitor.GetRequiredService<IWatchlistService>();

        await watchlist.Toggle(IdOf(7208, 11));

        Assert.False(watchlist.CanWatch);
        Assert.Empty(watchlist.Watched);
    }

    [Fact]
    public async Task Watch_WhenTheApiGetsNoSignIn_ShouldRefuse()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7209, 11);
        await using var visitor = await Open(@event, isSignedIn: false);

        var watch = () =>
            visitor.GetRequiredService<INoTimingUserSessionRepository>().Watch(userId.ToString(), 7209, IdOf(7209, 11));

        await Assert.ThrowsAsync<UnauthorizedException>(watch);
    }

    [Fact]
    public async Task Watch_WhenTheParticipationIsInAnotherEvent_ShouldRefuse()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7210, 11);
        await Seed(api, 7211, 11);
        await using var ui = await Open(@event);

        var watch = () =>
            ui.GetRequiredService<INoTimingUserSessionRepository>().Watch(userId.ToString(), 7210, IdOf(7211, 11));

        var refusal = await Assert.ThrowsAsync<RefusedException>(watch);
        Assert.Equal(404, refusal.StatusCode);
    }

    static int IdOf(int eventId, int number)
    {
        return (eventId * 1000) + number;
    }

    async Task<(EventInformation Event, int UserId)> Seed(NoTimingApiDriver api, int eventId, params int[] numbers)
    {
        var user = await api.RegisterUser(PERSON);
        var @event = IntegrationPayloadFactory.EventInformation(eventId);
        await api.Create(@event);
        foreach (var number in numbers)
        {
            await api.Create(
                IntegrationPayloadFactory.ActiveParticipation(
                    eventId,
                    number,
                    id: IdOf(eventId, number),
                    startTime: DateTimeOffset.UtcNow.Date.AddHours(9)
                )
            );
        }

        return (@event, user.Id);
    }

    async Task<UiDriver> Open(EventInformation @event, bool isSignedIn = true)
    {
        var ui = new UiDriver(
            _fixture.NoTimingBaseUrl,
            isSignedIn ? await _fixture.SignInAsync(PERSON) : null,
            "Watchlist"
        );
        await ui.Start();
        await ui.Connect(@event);
        await ui.GetRequiredService<IDashboardParticipations>().Load();
        await ui.GetRequiredService<IWatchlistService>().Load();
        return ui;
    }

    static Task<NoTimingUserSessionStateModel?> ReadState(UiDriver ui)
    {
        return ui.GetRequiredService<IUiUserSession>().GetCurrent();
    }

    static async Task<IEnumerable<int>> StoredWatches(UiDriver ui)
    {
        return (await ReadState(ui))!.WatchedParticipationIds;
    }

    static async Task WaitFor(Func<bool> condition, string expectation)
    {
        var deadline = DateTimeOffset.UtcNow.Add(TIMEOUT);
        while (!condition())
        {
            if (DateTimeOffset.UtcNow > deadline)
            {
                throw new TimeoutException($"The Ui did not {expectation}.");
            }

            await Task.Delay(50);
        }
    }
}
