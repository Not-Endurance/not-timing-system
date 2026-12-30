using NC.Application.RealtimeChange;
using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Judge.Contracts.Features.Core.Handouts;
using NoTiming.Judge.Contracts.Features.Core.Rankings;

namespace NoTiming.IntegrationTests;

/// <summary>What the Judge's handouts and rankings do when a participation changes.</summary>
public sealed class JudgeParticipationChangeTests : IClassFixture<NoTimingIntegrationFixture>
{
    // The phase form holds a time of day and puts it on the current date.
    static readonly DateTimeOffset START = DateTimeOffset.UtcNow.Date.AddHours(8);

    readonly NoTimingIntegrationFixture _fixture;

    public JudgeParticipationChangeTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Handouts_WhenPhaseIsCompleteAndHandoutWasPrinted_ShouldNotComeBackOnOtherChanges()
    {
        const int eventId = 1961;
        using var api = new NoTimingApiDriver(_fixture);
        await using var judge = await ConnectJudge(
            api,
            eventId,
            IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: 19611, startTime: START)
        );
        var handouts = judge.GetRequiredService<IHandoutsService>();
        await CompletePhase(judge);
        await handouts.Delete([Assert.Single(handouts.Documents)]);

        await judge.GetRequiredService<IParticipationRepository>().SetInspection(judge.SelectedId, true);
        await CorrectFirstPresentation(judge, START.AddMinutes(37));

        Assert.Empty(handouts.Documents);
        Assert.Empty(await api.ReadHandouts(eventId));
    }

    [Fact]
    public async Task Handouts_WhenPhaseWasCompleteBeforeConnecting_ShouldNotBeCreatedOnOtherChanges()
    {
        const int eventId = 1966;
        using var api = new NoTimingApiDriver(_fixture);
        var participation = IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: 19661, startTime: START);
        participation.Update(
            new PhaseUpdateModel(participation.Phases.First())
            {
                ArriveTime = START.AddMinutes(30),
                PresentTime = START.AddMinutes(35),
            }
        );
        await using var judge = await ConnectJudge(api, eventId, participation);

        await judge.GetRequiredService<IParticipationRepository>().SetInspection(judge.SelectedId, true);

        Assert.Empty(await api.ReadHandouts(eventId));
    }

    [Fact]
    public async Task Handouts_WhenPhaseCompletesAndHandoutExists_ShouldKeepIt()
    {
        const int eventId = 1962;
        using var api = new NoTimingApiDriver(_fixture);
        await using var judge = await ConnectJudge(
            api,
            eventId,
            IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: 19621, startTime: START)
        );
        Assert.True(await judge.GetRequiredService<ICreateHandout>().Create(1));
        var existing = Assert.Single(await api.ReadHandouts(eventId));

        await CompletePhase(judge);

        Assert.Equal(existing.Id, Assert.Single(await api.ReadHandouts(eventId)).Id);
    }

    [Fact]
    public async Task Reload_WhenTimeWasCorrected_ShouldShowTheCorrectedTime()
    {
        const int eventId = 1963;
        var corrected = START.AddMinutes(37);
        using var api = new NoTimingApiDriver(_fixture);
        await using var judge = await ConnectJudge(
            api,
            eventId,
            IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: 19631, startTime: START)
        );
        await CompletePhase(judge);
        await CorrectFirstPresentation(judge, corrected);

        var handouts = judge.GetRequiredService<IHandoutsService>();
        await handouts.Reload();

        var entry = Assert.Single(Assert.Single(handouts.Documents).Entries);
        Assert.Equal(corrected, entry.Participation.Phases.First().PresentTime?.ToDateTimeOffset());
    }

    [Fact]
    public async Task Rankings_WhenSeveralParticipationsChangeAtOnce_ShouldShowEveryChange()
    {
        const int eventId = 1964;
        var numbers = Enumerable.Range(1, 5).ToList();
        var stored = numbers.Select(Create).ToArray();
        using var api = new NoTimingApiDriver(_fixture);
        await using var judge = await ConnectJudge(api, eventId, stored);
        await api.Create(IntegrationPayloadFactory.Ranking(eventId, stored, 19649));
        var rankings = judge.GetRequiredService<IRankingService>();
        var changes = judge.GetRequiredService<ChangeListener<Participation>>();

        var changed = numbers.Select(Create).ToList();
        foreach (var participation in changed)
        {
            participation.Process(
                new Snapshot(
                    participation.Combination.Number,
                    SnapshotType.Arrive,
                    SnapshotMethod.Manual,
                    new Timestamp(START.AddMinutes(30))
                )
            );
        }
        await Task.WhenAll(changed.Select(changes.Apply));

        var ranking = Assert.Single(rankings.Rankings);
        Assert.All(ranking.Entries, x => Assert.NotNull(x.Participation.Phases.Current.ArriveTime));

        static Participation Create(int number)
        {
            return IntegrationPayloadFactory.TwoPhaseParticipation(
                eventId,
                number,
                id: 19640 + number,
                startTime: START
            );
        }
    }

    [Fact]
    public async Task Rankings_WhenTimeIsCorrectedInCompletedPhase_ShouldShowTheCorrectedTime()
    {
        const int eventId = 1965;
        var corrected = START.AddMinutes(37);
        var participation = IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: 19651, startTime: START);
        using var api = new NoTimingApiDriver(_fixture);
        await using var judge = await ConnectJudge(api, eventId, participation);
        await api.Create(IntegrationPayloadFactory.Ranking(eventId, [participation], 19659));
        var rankings = judge.GetRequiredService<IRankingService>();
        await CompletePhase(judge);

        await CorrectFirstPresentation(judge, corrected);

        var entry = Assert.Single(Assert.Single(rankings.Rankings).Entries);
        Assert.Equal(corrected, entry.Participation.Phases.First().PresentTime?.ToDateTimeOffset());
    }

    async Task<JudgeDriver> ConnectJudge(NoTimingApiDriver api, int eventId, params Participation[] participations)
    {
        var eventInformation = IntegrationPayloadFactory.EventInformation(eventId);
        await api.Create(eventInformation);
        foreach (var participation in participations)
        {
            await api.Create(participation);
        }

        var judge = new JudgeDriver(_fixture.NoTimingBaseUrl, await _fixture.SignInManagerAsync());
        await judge.Start();
        await judge.Connect(eventInformation);
        await judge.GetRequiredService<IParticipationContext>().Load();
        return judge;
    }

    static Task CompletePhase(JudgeDriver judge)
    {
        return UpdateFirstPhase(judge, START.AddMinutes(30), START.AddMinutes(35));
    }

    static Task CorrectFirstPresentation(JudgeDriver judge, DateTimeOffset time)
    {
        return UpdateFirstPhase(judge, START.AddMinutes(30), time);
    }

    static async Task UpdateFirstPhase(JudgeDriver judge, DateTimeOffset arrive, DateTimeOffset present)
    {
        var phase = Assert.Single(judge.Participations).Phases.First();
        var model = new PhaseUpdateModel(phase) { ArriveTime = arrive, PresentTime = present };
        await judge.GetRequiredService<IKrudFormService<PhaseUpdateModel>>().Update(model);
    }
}
