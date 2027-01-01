using MongoDB.Bson;
using MongoDB.Driver;
using NC.Application.CRUD.Ports;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Ui.Contracts.Features.Snapshots;

namespace NoTiming.IntegrationTests;

/// <summary>A captured time stays until it is recorded or removed, whatever happens to the connection, the page or the other devices.</summary>
public sealed class SnapshotDraftTests : IClassFixture<NoTimingIntegrationFixture>
{
    static readonly IntegrationUser OFFICIAL = new(
        "official.drafts@integration.test",
        "drafts-user",
        "Drafts Official"
    );
    static readonly IntegrationUser OTHER_PERSON = new("other.drafts@integration.test", "other-user", "Other Official");
    static readonly TimeSpan TIMEOUT = TimeSpan.FromSeconds(30);

    readonly NoTimingIntegrationFixture _fixture;

    public SnapshotDraftTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Capture_WhenTheConnectionIsLost_ShouldKeepTheTimeAndStoreItAfterTheReconnect()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7101, 61, 62);
        using var link = new CuttableLink(_fixture.NoTimingPort);
        await using var phone = await Open(@event, link.Url);
        var snapshots = phone.GetRequiredService<ISnapshotService>();
        Select(snapshots, 61);
        Select(snapshots, 62);
        await WaitForStored(api, userId, 7101, ("61", null), ("62", null));

        link.Cut();
        SetTime(snapshots, 61, "11:00:01");
        SetTime(snapshots, 62, "11:00:02");
        await WaitFor(() => snapshots.UnsavedCount == 2, "count the times that are not saved");
        link.Restore();

        await WaitForStored(api, userId, 7101, ("61", "11:00:01"), ("62", "11:00:02"));
        await WaitFor(() => snapshots.UnsavedCount == 0, "confirm the times");
        Assert.Equal(["11:00:01", "11:00:02"], snapshots.Snapshots.Select(x => x.Timestamp?.ToString()));
    }

    [Fact]
    public async Task Load_WhenThePageClosedWithUnsavedTimes_ShouldRestoreAndStoreThem()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7102, 61);
        var browser = new InMemoryBrowserStorage();
        using (var link = new CuttableLink(_fixture.NoTimingPort))
        {
            await using var closedPage = await Open(@event, link.Url, browser);
            var closed = closedPage.GetRequiredService<ISnapshotService>();
            Select(closed, 61);
            await WaitForStored(api, userId, 7102, ("61", null));
            link.Cut();
            SetTime(closed, 61, "11:00:01");
        }

        await using var page = await Open(@event, browser: browser);

        var restored = Assert.Single(page.GetRequiredService<ISnapshotService>().Snapshots);
        Assert.Equal("11:00:01", restored.Timestamp?.ToString());
        await WaitForStored(api, userId, 7102, ("61", "11:00:01"));
    }

    [Fact]
    public async Task SelectForSnapshot_WhenAnotherDeviceCapturedANumber_ShouldKeepItsTime()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7103, 71, 72);
        await using var first = await Open(@event);
        await using var second = await Open(@event);
        Select(first.GetRequiredService<ISnapshotService>(), 71);
        SetTime(first.GetRequiredService<ISnapshotService>(), 71, "11:00:01");
        await WaitForStored(api, userId, 7103, ("71", "11:00:01"));

        Select(second.GetRequiredService<ISnapshotService>(), 71);
        Select(second.GetRequiredService<ISnapshotService>(), 72);

        await WaitForStored(api, userId, 7103, ("71", "11:00:01"), ("72", null));
        // The server answers with the time it kept, so the second device shows it too.
        var kept = second.GetRequiredService<ISnapshotService>().Snapshots.Single(x => x.Number == 71);
        Assert.Equal("11:00:01", kept.Timestamp?.ToString());
    }

    [Fact]
    public async Task Capture_WhenTwoDevicesCaptureTheSameNumber_ShouldKeepTheEarlierTime()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7104, 71);
        await using var first = await Open(@event);
        await using var second = await Open(@event);
        var early = first.GetRequiredService<ISnapshotService>();
        var late = second.GetRequiredService<ISnapshotService>();
        Select(early, 71);
        Select(late, 71);

        SetTime(late, 71, "11:00:05");
        await WaitForStored(api, userId, 7104, ("71", "11:00:05"));
        SetTime(early, 71, "11:00:03");

        await WaitForStored(api, userId, 7104, ("71", "11:00:03"));
    }

    [Fact]
    public async Task UpdateTimestamp_WhenThePersonCorrectsTheirOwnTime_ShouldStoreTheLaterTime()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7105, 71);
        await using var ui = await Open(@event);
        var snapshots = ui.GetRequiredService<ISnapshotService>();
        Select(snapshots, 71);
        SetTime(snapshots, 71, "11:00:01");

        SetTime(snapshots, 71, "11:00:09");

        await WaitForStored(api, userId, 7105, ("71", "11:00:09"));
    }

    [Fact]
    public async Task Remove_WhenAnotherDeviceCapturedTheNumberMeanwhile_ShouldKeepItsTimeAndShowIt()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7106, 71);
        await using var first = await Open(@event);
        var removing = first.GetRequiredService<ISnapshotService>();
        Select(removing, 71);
        await WaitForStored(api, userId, 7106, ("71", null));
        await using var second = await Open(@event);
        SetTime(second.GetRequiredService<ISnapshotService>(), 71, "11:00:01");
        await WaitForStored(api, userId, 7106, ("71", "11:00:01"));

        removing.Remove(removing.Snapshots.Single());

        await WaitFor(() => removing.Snapshots.Any(x => x.Timestamp != null), "show the other device's time");
        await WaitForStored(api, userId, 7106, ("71", "11:00:01"));
    }

    [Fact]
    public async Task Snapshots_WhenTheParticipationWasEliminated_ShouldStillShowItsCapturedTime()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7107, 71, 72);
        await using (var ui = await Open(@event))
        {
            Select(ui.GetRequiredService<ISnapshotService>(), 71);
            SetTime(ui.GetRequiredService<ISnapshotService>(), 71, "11:00:01");
            await WaitForStored(api, userId, 7107, ("71", "11:00:01"));
        }

        var eliminated = (await api.ReadParticipations(7107)).Single(x => x.Combination.Number == 71);
        eliminated.Withdraw();
        await api.Update(eliminated);
        await using var reopened = await Open(@event);

        var shown = Assert.Single(reopened.GetRequiredService<ISnapshotService>().Snapshots);
        Assert.Equal("11:00:01", shown.Timestamp?.ToString());
    }

    [Fact]
    public async Task SelectForSnapshot_WhenTwoDevicesMakeTheFirstChange_ShouldCreateOneSession()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7108, 71, 72, 73, 74);
        var pages = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Open(@event)));

        await Task.WhenAll(
            pages.Select((x, index) => Task.Run(() => Select(x.GetRequiredService<ISnapshotService>(), 71 + index)))
        );

        await WaitForStored(api, userId, 7108, ("71", null), ("72", null), ("73", null), ("74", null));
        var sessions = new MongoClient(_fixture.MongoConnectionString)
            .GetDatabase("nts")
            .GetCollection<BsonDocument>("event_user_sessions");
        Assert.Equal(1, await sessions.CountDocumentsAsync(new BsonDocument("EventId", 7108)));
        foreach (var page in pages)
        {
            await page.DisposeAsync();
        }
    }

    [Fact]
    public async Task AppendSent_WhenTheAnswerWasLostAndItIsRepeated_ShouldAddTheGroupOnce()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7109, 71, 72);
        await using var ui = await Open(@event);
        var snapshots = ui.GetRequiredService<ISnapshotService>();
        Select(snapshots, 71);
        Select(snapshots, 72);
        SetTime(snapshots, 71, "11:00:01");
        await WaitForStored(api, userId, 7109, ("71", "11:00:01"), ("72", null));
        var sessions = ui.GetRequiredService<INoTimingUserSessionRepository>();
        var sent = new SentSnapshotsModel
        {
            UserIdentifier = userId,
            Group = new SnapshotGroupModel
            {
                ChangeId = "the-same-change",
                Type = SnapshotType.Arrive,
                Entries =
                [
                    new SnapshotModel
                    {
                        Number = 71,
                        Name = "Rider",
                        Timestamp = "11:00:01",
                    },
                ],
            },
        };

        await sessions.AppendSent(7109, sent);
        await sessions.AppendSent(7109, sent);

        var stored = await sessions.ReadByUserIdentifier(userId, 7109);
        Assert.Single(stored!.State!.SnapshotHistory);
        Assert.Equal(72, Assert.Single(stored.State.SnapshotSelections).Number);
    }

    [Fact]
    public async Task SaveSnapshot_WhenTheAnswerWasLostAndItIsRepeated_ShouldKeepTheCorrectionMadeMeanwhile()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (_, userId) = await Seed(api, 7113, 71);
        await using var ui = new UiDriver(
            _fixture.NoTimingBaseUrl,
            await _fixture.SignInAsync(OFFICIAL),
            "RepeatedSave"
        );
        var sessions = ui.GetRequiredService<INoTimingUserSessionRepository>();
        var capture = Change("capture", "11:00:05", replaced: null);
        await sessions.SaveSnapshot(7113, Change("other-device", "11:00:09", replaced: null));
        await sessions.SaveSnapshot(7113, capture);
        await sessions.SaveSnapshot(7113, Change("correction", "11:00:07", replaced: "11:00:05"));

        var repeated = await sessions.SaveSnapshot(7113, capture);

        Assert.Equal(("11:00:07", "11:00:09"), (repeated.Stored.Timestamp, repeated.DiscardedTimestamp));
        await WaitForStored(api, userId, 7113, ("71", "11:00:07"));

        SnapshotSaveModel Change(string id, string time, string? replaced)
        {
            return new SnapshotSaveModel
            {
                ChangeId = id,
                UserIdentifier = userId,
                Snapshot = new SnapshotModel
                {
                    Number = 71,
                    Name = "Rider",
                    Timestamp = time,
                },
                ReplacedTimestamp = replaced,
            };
        }
    }

    [Fact]
    public async Task SaveSnapshot_WhenSomeoneElseIsSignedInByNow_ShouldBeRefused()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7110, 71);
        await api.RegisterUser(OTHER_PERSON);
        await using var ui = new UiDriver(
            _fixture.NoTimingBaseUrl,
            await _fixture.SignInAsync(OTHER_PERSON),
            "SomeoneElse"
        );
        var change = new SnapshotSaveModel
        {
            UserIdentifier = userId,
            Snapshot = new SnapshotModel
            {
                Number = 71,
                Name = "Rider",
                Timestamp = "11:00:01",
            },
        };

        var save = () => ui.GetRequiredService<INoTimingUserSessionRepository>().SaveSnapshot(@event.Id, change);

        var refusal = await Assert.ThrowsAsync<RefusedException>(save);
        Assert.Equal(403, refusal.StatusCode);
    }

    [Fact]
    public async Task Publish_WhenSomeTimesAreRefused_ShouldMoveOnlyTheRecordedOnesToTheHistory()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, userId) = await Seed(api, 7111, 81, 82, 83);
        await using var ui = await Open(@event);
        var snapshots = ui.GetRequiredService<ISnapshotService>();
        foreach (var (number, time) in new[] { (81, "11:00:01"), (82, "03:00:00"), (83, "11:00:03") })
        {
            Select(snapshots, number);
            SetTime(snapshots, number, time);
        }

        var outcomes = await snapshots.Publish(SnapshotType.Arrive);

        Assert.Equal(82, Assert.Single(outcomes, x => x.IsRefused).Number);
        Assert.Equal([81, 83], Assert.Single(snapshots.History).Entries.Select(x => x.Number));
        var kept = Assert.Single(snapshots.Snapshots);
        Assert.Equal(82, kept.Number);
        Assert.Contains("cannot be sooner than", snapshots.GetRefusalReason(kept));
        await WaitForStored(api, userId, 7111, ("82", "03:00:00"));
        var arrivals = (await api.ReadParticipations(7111)).ToDictionary(
            x => x.Combination.Number,
            x => x.Phases[0].ArriveTime?.ToString()
        );
        Assert.Equal(("11:00:01", null, "11:00:03"), (arrivals[81], arrivals[82], arrivals[83]));
    }

    [Fact]
    public async Task Publish_WhenEveryTimeIsRefused_ShouldAddNothingToTheHistoryAndKeepTheReasonUntilItIsCorrected()
    {
        using var api = new NoTimingApiDriver(_fixture);
        var (@event, _) = await Seed(api, 7112, 81);
        await using var ui = await Open(@event);
        var snapshots = ui.GetRequiredService<ISnapshotService>();
        Select(snapshots, 81);
        SetTime(snapshots, 81, "11:00:01");
        await snapshots.RePublish(new SnapshotGroup(snapshots.Snapshots, SnapshotType.Arrive), SnapshotType.Arrive);
        SetTime(snapshots, 81, "11:00:09");

        await snapshots.Publish(SnapshotType.Arrive);
        var reason = snapshots.GetRefusalReason(snapshots.Snapshots.Single());
        SetTime(snapshots, 81, "11:00:01");

        Assert.Contains("11:00:01", reason);
        Assert.Empty(snapshots.History);
        Assert.Null(snapshots.GetRefusalReason(snapshots.Snapshots.Single()));
    }

    async Task<(EventInformation Event, string UserId)> Seed(NoTimingApiDriver api, int eventId, params int[] numbers)
    {
        var user = await api.RegisterUser(OFFICIAL);
        var @event = IntegrationPayloadFactory.EventInformation(eventId);
        await api.Create(@event);
        foreach (var number in numbers)
        {
            await api.Create(
                IntegrationPayloadFactory.ActiveParticipation(
                    eventId,
                    number,
                    id: (eventId * 1000) + number,
                    startTime: DateTimeOffset.UtcNow.Date.AddHours(9)
                )
            );
        }

        await api.Create(IntegrationPayloadFactory.Official(eventId, user.Id, id: eventId + 9000));
        return (@event, user.Id.ToString());
    }

    async Task<UiDriver> Open(EventInformation @event, Uri? url = null, InMemoryBrowserStorage? browser = null)
    {
        var ui = new UiDriver(
            url ?? _fixture.NoTimingBaseUrl,
            await _fixture.SignInAsync(OFFICIAL),
            "SnapshotDrafts",
            browser: browser
        );
        await ui.Start();
        await ui.Connect(@event);
        await ui.GetRequiredService<ISnapshotService>().Load();
        return ui;
    }

    static void Select(ISnapshotService snapshots, int number)
    {
        snapshots.SelectForSnapshot(snapshots.Participations.Single(x => x.Combination.Number == number));
    }

    static void SetTime(ISnapshotService snapshots, int number, string time)
    {
        snapshots.UpdateTimestamp(snapshots.Snapshots.Single(x => x.Number == number), new Timestamp(time));
    }

    async Task WaitForStored(
        NoTimingApiDriver api,
        string userId,
        int eventId,
        params (string Number, string? Time)[] expected
    )
    {
        var cookie = await _fixture.SignInAsync(OFFICIAL);
        var stored = "nothing";
        await WaitFor(
            async () =>
            {
                var selections = (await api.ReadUserSession(userId, eventId, cookie))?.State?.SnapshotSelections ?? [];
                stored = Describe(selections.Select(x => (x.Number.ToString(), x.Timestamp)));
                return stored == Describe(expected);
            },
            () => $"store {Describe(expected)}. Stored: {stored}"
        );
    }

    static string Describe(IEnumerable<(string Number, string? Time)> snapshots)
    {
        return string.Join(", ", snapshots.OrderBy(x => x.Number).Select(x => $"#{x.Number} {x.Time ?? "no time"}"));
    }

    static Task WaitFor(Func<bool> condition, string expectation)
    {
        return WaitFor(() => Task.FromResult(condition()), () => expectation);
    }

    static async Task WaitFor(Func<Task<bool>> condition, Func<string> expectation)
    {
        var deadline = DateTimeOffset.UtcNow.Add(TIMEOUT);
        while (!await condition())
        {
            if (DateTimeOffset.UtcNow > deadline)
            {
                throw new TimeoutException($"The Ui did not {expectation()}.");
            }

            await Task.Delay(50);
        }
    }
}
