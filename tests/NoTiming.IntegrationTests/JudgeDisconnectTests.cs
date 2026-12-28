using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Judge.Contracts.Features.Core;
using NoTiming.Judge.Contracts.Features.Core.Handouts;
using NoTiming.Judge.Contracts.Features.Core.Rankings;

namespace NoTiming.IntegrationTests;

/// <summary>The Judge keeps nothing of an event after it leaves it.</summary>
public sealed class JudgeDisconnectTests : IClassFixture<NoTimingIntegrationFixture>
{
    static readonly DateTimeOffset START = DateTimeOffset.UtcNow.Date.AddHours(8);

    readonly NoTimingIntegrationFixture _fixture;

    public JudgeDisconnectTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Disconnect_WhenEventStateIsLoaded_ShouldClearIt()
    {
        const int eventId = 1981;
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, eventId);
        await using var judge = await ConnectJudge(eventId);

        await judge.Disconnect();

        AssertNothingHeld(judge);
    }

    [Fact]
    public async Task Connect_WhenConnectedToAnotherEvent_ShouldSelectAParticipationOfTheNewEvent()
    {
        const int oldEventId = 1982;
        const int newEventId = 1983;
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, oldEventId);
        await CreateEvent(api, newEventId);
        await using var judge = await ConnectJudge(oldEventId);

        // Without a disconnect first: the socket service leaves the old event itself.
        await judge.Connect(IntegrationPayloadFactory.EventInformation(newEventId));

        var context = judge.GetRequiredService<IParticipationContext>();
        Assert.Equal(newEventId, context.Selected?.EventId);
        Assert.Equal(newEventId, Assert.Single(context.Participations).EventId);
        Assert.Equal(newEventId, Assert.Single(judge.GetRequiredService<IRankingService>().Rankings).EventId);
        var handout = Assert.Single(judge.GetRequiredService<IHandoutsService>().Documents);
        Assert.Equal(newEventId, Assert.Single(handout.Entries).Participation.EventId);
    }

    [Fact]
    public async Task Reset_WhenConnected_ShouldLeaveTheEvent()
    {
        const int eventId = 1984;
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, eventId);
        await using var judge = await ConnectJudge(eventId);

        await judge.GetRequiredService<IDashService>().Reset();

        Assert.Null(judge.GetRequiredService<INoTimingSocketContext>().Event);
        AssertNothingHeld(judge);
    }

    async Task<JudgeDriver> ConnectJudge(int eventId)
    {
        var judge = new JudgeDriver(_fixture.NoTimingBaseUrl, await _fixture.SignInManagerAsync());
        await judge.Start();
        await judge.Connect(IntegrationPayloadFactory.EventInformation(eventId));

        Assert.NotNull(judge.GetRequiredService<IParticipationContext>().Selected);
        Assert.NotEmpty(judge.GetRequiredService<IHandoutsService>().Documents);
        Assert.NotEmpty(judge.GetRequiredService<IRankingService>().Rankings);
        await judge.GetRequiredService<IParticipationRepository>().SetRepresentation(judge.SelectedId, false);
        Assert.NotEmpty(judge.RecentlyChanged);
        return judge;
    }

    static async Task CreateEvent(NoTimingApiDriver api, int eventId)
    {
        var participation = IntegrationPayloadFactory.TwoPhaseParticipation(
            eventId,
            1,
            id: eventId * 10,
            startTime: START
        );
        await api.Create(IntegrationPayloadFactory.EventInformation(eventId));
        await api.Create(participation);
        await api.Create(IntegrationPayloadFactory.Handout(participation, eventId * 10 + 1));
        await api.Create(IntegrationPayloadFactory.Ranking(eventId, [participation], eventId * 10 + 2));
    }

    static void AssertNothingHeld(JudgeDriver judge)
    {
        Assert.Null(judge.GetRequiredService<IParticipationContext>().Selected);
        Assert.Empty(judge.Participations);
        Assert.Empty(judge.RecentlyChanged);
        Assert.Empty(judge.GetRequiredService<IHandoutsService>().Documents);
        Assert.Empty(judge.GetRequiredService<IRankingService>().Rankings);
    }
}
