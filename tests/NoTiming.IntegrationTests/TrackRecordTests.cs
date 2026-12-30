using System.Net;
using NC.Serialization.JSON;
using NC.Structures;
using NoTiming.Application.Contracts.TrackRecords;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Objects;
using NoTiming.Domain.Core.Objects.TrackRecords;
using NoTiming.IntegrationTests.Authentication.Harness;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;

namespace NoTiming.IntegrationTests;

/// <summary>What a signed-in user without any role reads about an athlete or a horse.</summary>
public sealed class TrackRecordTests : IClassFixture<NoTimingIntegrationFixture>
{
    const int PAST_EVENT = 3101;
    const int RUNNING_EVENT = 3102;
    const int RIDE = 3110;
    const int ATHLETE = RIDE + 100;
    const int HORSE = RIDE + 200;

    readonly NoTimingIntegrationFixture _fixture;

    public TrackRecordTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("api/track-records/athlete")]
    [InlineData("api/track-records/horse/1")]
    public async Task Read_WhenAnonymous_ShouldBeUnauthorized(string route)
    {
        using var response = await Get(route, cookie: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Read_WhenSignedIn_ShouldGiveRidesOfPastEventsOnly()
    {
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, PAST_EVENT, RIDE, DateTimeOffset.UtcNow.AddDays(-30), isOver: true);
        await CreateEvent(api, RUNNING_EVENT, RIDE + 1, DateTimeOffset.UtcNow, isOver: false);
        var cookie = await _fixture.SignInAsync(
            new IntegrationUser("track-record@example.test", "track-record", "Member")
        );

        var athletes = await Read<TrackRecordSubjectModel[]>("api/track-records/athlete", cookie);
        var athlete = await Read<TrackRecordModel>($"api/track-records/athlete/{ATHLETE}", cookie);
        var horse = await Read<TrackRecordModel>($"api/track-records/Horse/{HORSE}", cookie);
        using var running = await Get($"api/track-records/athlete/{ATHLETE + 1}", cookie);

        Assert.Contains(athletes, x => x.Id == ATHLETE);
        Assert.DoesNotContain(athletes, x => x.Id == ATHLETE + 1);
        Assert.Equal(HttpStatusCode.NotFound, running.StatusCode);
        foreach (var record in new[] { athlete.MapToEntity(), horse.MapToEntity() })
        {
            var entry = Assert.Single(record.Entries);
            Assert.Equal((PAST_EVENT, RIDE), (entry.Event.Id, entry.Participation.Id));
            Assert.Equal(1, Assert.Single(entry.Placings).Rank);
        }
        Assert.Equal(TrackRecordKind.Horse, horse.Subject.Kind);
    }

    [Fact]
    public async Task Read_WhenKindIsUnknown_ShouldBeBadRequest()
    {
        var cookie = await _fixture.SignInAsync(
            new IntegrationUser("track-record-kind@example.test", "track-record-kind", "Member")
        );

        using var response = await Get("api/track-records/club", cookie);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    static async Task CreateEvent(NoTimingApiDriver api, int eventId, int rideId, DateTimeOffset start, bool isOver)
    {
        var span = new EventSpan(start, start.AddDays(1), "Europe/Sofia");
        await api.Create(IntegrationPayloadFactory.EventInformation(eventId, span));
        Participation ride = IntegrationPayloadFactory.ActiveParticipation(eventId, 1, rideId, startTime: start);
        await api.Create(ride);
        await api.Create(IntegrationPayloadFactory.Ranking(eventId, [ride], id: rideId + 1000));
        if (isOver)
        {
            // Reading the active events closes the ones that are over, as the apps do.
            await api.ReadActiveEventInformation();
        }
    }

    async Task<T> Read<T>(string route, string cookie)
        where T : class
    {
        using var response = await Get(route, cookie);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).FromJson<Result<T>>().Data!;
    }

    async Task<HttpResponseMessage> Get(string route, string? cookie)
    {
        using var client = new HttpClient { BaseAddress = _fixture.NoTimingBaseUrl };
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        if (cookie != null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        return await client.SendAsync(request);
    }
}
