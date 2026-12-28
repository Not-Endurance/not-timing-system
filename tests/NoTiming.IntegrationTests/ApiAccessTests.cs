using System.Net;
using System.Text;
using NC.Serialization.JSON;
using NC.Structures;
using NoTiming.Application.Contracts.Setup.Models;
using NoTiming.IntegrationTests.Authentication.Harness;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using CoreOfficialModel = NoTiming.Application.Contracts.Core.Models.OfficialModel;

namespace NoTiming.IntegrationTests;

/// <summary>Who may read and write what: visitors, signed-in users, an event's operators and managers.</summary>
public sealed class ApiAccessTests : IClassFixture<NoTimingIntegrationFixture>
{
    static readonly DateTimeOffset START = DateTimeOffset.UtcNow.Date.AddHours(8);

    readonly NoTimingIntegrationFixture _fixture;

    public ApiAccessTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("GET", "api/configure-event")]
    [InlineData("GET", "api/configure-event/1")]
    [InlineData("GET", "api/operators")]
    [InlineData("GET", "api/handouts")]
    [InlineData("GET", "api/athletes")]
    [InlineData("GET", "api/horses")]
    [InlineData("GET", "api/clubs")]
    [InlineData("GET", "api/settings/1")]
    [InlineData("GET", "api/users")]
    [InlineData("POST", "api/event")]
    [InlineData("POST", "api/event/1/start")]
    [InlineData("DELETE", "api/event/1/reset")]
    [InlineData("PATCH", "api/participations")]
    [InlineData("DELETE", "api/participations/1")]
    [InlineData("POST", "api/participations/1/1/withdraw")]
    [InlineData("POST", "event-bus/judge/negotiate?connectionGroup=1")]
    public async Task Request_WhenAnonymous_ShouldBeUnauthorized(string method, string route)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await Send(method, route, cookie: null));
    }

    [Theory]
    [InlineData("api/event")]
    [InlineData("api/event/active")]
    [InlineData("api/event/past")]
    [InlineData("api/participations")]
    [InlineData("api/rankings")]
    [InlineData("api/officials")]
    [InlineData("api/countries")]
    public async Task Read_WhenAnonymousAndPublic_ShouldSucceed(string route)
    {
        Assert.Equal(HttpStatusCode.OK, await Send("GET", route, cookie: null));
    }

    [Fact]
    public async Task Request_WhenUserRunsNoEvent_ShouldBeForbidden()
    {
        var (cookie, _) = await SignIn("bystander");

        Assert.Equal(HttpStatusCode.Forbidden, await Send("GET", "api/users", cookie));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("GET", "api/athletes", cookie));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", "api/clubs", cookie, new ClubModel()));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", "api/configure-event", cookie, new { }));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", "api/event/1/start", cookie));
        Assert.Equal(
            HttpStatusCode.Forbidden,
            await Send("POST", "event-bus/judge/negotiate?connectionGroup=1", cookie)
        );
    }

    [Fact]
    public async Task Request_WhenOperator_ShouldReachOnlyTheirEvent()
    {
        const int ownEvent = 2101;
        const int otherEvent = 2102;
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, ownEvent);
        await CreateEvent(api, otherEvent);
        var (cookie, userId) = await SignIn("operator");
        await api.Create(IntegrationPayloadFactory.Operator(ownEvent, userId, id: ownEvent));

        Assert.Equal(HttpStatusCode.OK, await Send("POST", Withdraw(ownEvent), cookie));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", Withdraw(otherEvent), cookie));

        Assert.Equal(HttpStatusCode.OK, await Send("POST", "api/officials", cookie, Official(ownEvent)));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", "api/officials", cookie, Official(otherEvent)));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("DELETE", $"api/participations/{otherEvent * 10}", cookie));

        Assert.Equal(HttpStatusCode.OK, await Send("POST", Negotiate(ownEvent), cookie));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", Negotiate(otherEvent), cookie));

        // What events share is a manager's to change, and an operator's to read.
        Assert.Equal(HttpStatusCode.OK, await Send("GET", "api/athletes", cookie));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", "api/clubs", cookie, new ClubModel()));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("POST", $"api/event/{ownEvent}/reopen", cookie));
    }

    [Fact]
    public async Task Update_WhenOperatorNamesTheirEventForAnItemOfAnother_ShouldNotChangeIt()
    {
        const int ownEvent = 2103;
        const int otherEvent = 2104;
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, ownEvent);
        await CreateEvent(api, otherEvent);
        var official = IntegrationPayloadFactory.Official(otherEvent, userId: null, id: 21041);
        await api.Create(official);
        var (cookie, userId) = await SignIn("mover");
        await api.Create(IntegrationPayloadFactory.Operator(ownEvent, userId, id: ownEvent));

        var moved = CoreOfficialModel.MapFrom(official);
        moved.EventId = ownEvent;
        moved.Name = "Changed";
        await Send("PATCH", "api/officials", cookie, moved);

        var stored = Assert.Single(await api.ReadOfficials(otherEvent));
        Assert.Equal(official.Name, stored.Name);
    }

    [Fact]
    public async Task ConfigureEvents_WhenOperatorIsListedInOne_ShouldReturnAndUpdateOnlyThatOne()
    {
        const int ownSetup = 2105;
        const int otherSetup = 2106;
        var manager = await _fixture.SignInManagerAsync();
        var (cookie, userId) = await SignIn("setup");
        var own = Setup(ownSetup);
        own.Operators =
        [
            new()
            {
                Id = 21051,
                User = new UserModel { Id = userId, Email = "setup@example.test" },
            },
        ];
        Assert.Equal(HttpStatusCode.OK, await Send("POST", "api/configure-event", manager, own));
        Assert.Equal(HttpStatusCode.OK, await Send("POST", "api/configure-event", manager, Setup(otherSetup)));

        var visible = await Read<ConfigureEventModel[]>("api/configure-event", cookie);

        Assert.Equal(ownSetup, Assert.Single(visible).Id);
        Assert.Equal(HttpStatusCode.Forbidden, await Send("GET", $"api/configure-event/{otherSetup}", cookie));
        Assert.Equal(HttpStatusCode.OK, await Send("PATCH", "api/configure-event", cookie, own));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("PATCH", "api/configure-event", cookie, Setup(otherSetup)));
        Assert.Equal(HttpStatusCode.Forbidden, await Send("DELETE", $"api/configure-event/{ownSetup}", cookie));
    }

    [Fact]
    public async Task Write_WhenRequestHeaderIsMissing_ShouldBeForbidden()
    {
        var manager = await _fixture.SignInManagerAsync();

        var status = await Send("POST", "api/clubs", manager, new ClubModel { Id = 21071, Name = "X" }, header: false);

        Assert.Equal(HttpStatusCode.Forbidden, status);
    }

    static string Withdraw(int eventId)
    {
        return $"api/participations/{eventId}/{eventId * 10}/withdraw";
    }

    static string Negotiate(int eventId)
    {
        return $"event-bus/judge/negotiate?connectionGroup={eventId}";
    }

    static CoreOfficialModel Official(int eventId)
    {
        return CoreOfficialModel.MapFrom(IntegrationPayloadFactory.Official(eventId, userId: null));
    }

    static ConfigureEventModel Setup(int id)
    {
        return new ConfigureEventModel
        {
            Id = id,
            Name = $"Setup {id}",
            Location = "Sofia",
            Competitions = [],
            Officials = [],
            Loops = [],
            Combinations = [],
        };
    }

    static async Task CreateEvent(NoTimingApiDriver api, int eventId)
    {
        await api.Create(IntegrationPayloadFactory.EventInformation(eventId));
        await api.Create(
            IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: eventId * 10, startTime: START)
        );
    }

    async Task<(string Cookie, int UserId)> SignIn(string purpose)
    {
        var email = AccountTestData.Address(purpose);
        var cookie = await _fixture.SignInAsync(new IntegrationUser(email, purpose, purpose));
        return (cookie, await new MongoAccess(_fixture.MongoConnectionString).UserIdByEmailAsync(email));
    }

    async Task<T> Read<T>(string route, string cookie)
        where T : class
    {
        using var http = new HttpClient { BaseAddress = _fixture.NoTimingBaseUrl };
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Add("Cookie", cookie);
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).FromJson<Result<T>>().Data!;
    }

    async Task<HttpStatusCode> Send(
        string method,
        string route,
        string? cookie,
        object? payload = null,
        bool header = true
    )
    {
        using var http = new HttpClient { BaseAddress = _fixture.NoTimingBaseUrl };
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        if (payload != null)
        {
            request.Content = new StringContent(payload.ToJson(), Encoding.UTF8, "application/json");
        }

        if (cookie != null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        if (header && method != "GET")
        {
            request.Headers.Add("X-NTS-Request", "1");
        }

        using var response = await http.SendAsync(request);
        return response.StatusCode;
    }
}
