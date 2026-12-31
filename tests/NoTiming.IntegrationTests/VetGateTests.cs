using NC.Application.CRUD.Ports;
using NC.Application.RealtimeChange;
using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.IntegrationTests.Authentication.Harness;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using NoTiming.Ui.Contracts.Features.Access;
using UiSnapshot = NoTiming.Domain.Watcher.Snapshot;

namespace NoTiming.IntegrationTests;

/// <summary>Recording a vet-gate exam from the web app and from Judge, and what everyone else then sees.</summary>
public sealed class VetGateTests : IClassFixture<NoTimingIntegrationFixture>
{
    static readonly DateTimeOffset START = DateTimeOffset.UtcNow.Date.AddHours(8);
    static readonly IntegrationUser PERSON = new("vet-gate@example.test", "Vera", "Vet");
    static readonly TimeSpan TIMEOUT = TimeSpan.FromSeconds(10);

    readonly NoTimingIntegrationFixture _fixture;

    public VetGateTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData(2201, OfficialRole.VeterinaryWriter)]
    [InlineData(2202, OfficialRole.GroundJury)]
    [InlineData(2203, OfficialRole.ChiefSteward)]
    public async Task Record_WhenOfficialMayRecord_ShouldBeOfferedAndSaved(int eventId, OfficialRole role)
    {
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        await api.Create(IntegrationPayloadFactory.Official(eventId, userId, id: eventId, role));
        await using var ui = await ConnectUi(@event, cookie);

        await Record(ui, new VetGateExam(heartRate: 60));

        Assert.True(ui.GetRequiredService<IVetGateAccess>().CanRecordVetGate);
        Assert.Equal(60, (await ReadExam(api, eventId))?.HeartRate);
    }

    [Fact]
    public async Task Record_WhenOperator_ShouldBeOfferedAndSaved()
    {
        const int eventId = 2204;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        await api.Create(IntegrationPayloadFactory.Operator(eventId, userId, id: eventId));
        await using var ui = await ConnectUi(@event, cookie);

        await Record(ui, new VetGateExam(heartRate: 60));

        Assert.True(ui.GetRequiredService<IVetGateAccess>().CanRecordVetGate);
        Assert.Equal(60, (await ReadExam(api, eventId))?.HeartRate);
    }

    [Theory]
    [InlineData(2205, OfficialRole.TechnicalDelegate)]
    [InlineData(2206, null)]
    public async Task Record_WhenUserMayNotRecord_ShouldBeHiddenAndRefused(int eventId, OfficialRole? role)
    {
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        if (role != null)
        {
            await api.Create(IntegrationPayloadFactory.Official(eventId, userId, id: eventId, role.Value));
        }

        await using var ui = await ConnectUi(@event, cookie);

        Assert.False(ui.GetRequiredService<IVetGateAccess>().CanRecordVetGate);
        await Assert.ThrowsAnyAsync<RepositoryException>(() => Record(ui, new VetGateExam(heartRate: 60)));
        Assert.Null(await ReadExam(api, eventId));
    }

    [Fact]
    public async Task Record_WhenWriterOfAnotherEvent_ShouldBeRefused()
    {
        const int ownEvent = 2207;
        const int otherEvent = 2208;
        using var api = new NoTimingApiDriver(_fixture);
        await CreateEvent(api, ownEvent);
        var other = await CreateEvent(api, otherEvent);
        var (cookie, userId) = await SignIn();
        await api.Create(
            IntegrationPayloadFactory.Official(ownEvent, userId, id: ownEvent, OfficialRole.VeterinaryWriter)
        );
        await using var ui = await ConnectUi(other, cookie);

        await Assert.ThrowsAnyAsync<RepositoryException>(() => Record(ui, new VetGateExam(heartRate: 60)));

        Assert.False(ui.GetRequiredService<IVetGateAccess>().CanRecordVetGate);
        Assert.Null(await ReadExam(api, otherEvent));
    }

    [Fact]
    public async Task Record_WhenSavedInTheWebApp_ShouldReachJudgeAndVisitors()
    {
        const int eventId = 2209;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        await api.Create(
            IntegrationPayloadFactory.Official(eventId, userId, id: eventId, OfficialRole.VeterinaryWriter)
        );
        await using var judge = await ConnectJudge(@event);
        await using var visitor = await ConnectUi(@event, cookie: null);
        await using var writer = await ConnectUi(@event, cookie);
        var exam = new VetGateExam(
            heartRate: 70,
            gait: VetGateScore.C,
            remarks: "Lame",
            result: VetGateResult.Fail,
            vetInitials: "AB"
        );

        await Record(writer, exam);

        var seen = await visitor.WaitForParticipation(1, x => x.Phases.First().VetGate != null, TIMEOUT);
        await WaitUntil(() => judge.Participations.Single().Phases.First().VetGate != null);
        Assert.Equal(exam, seen.Phases.First().VetGate);
        Assert.Equal(exam, judge.Participations.Single().Phases.First().VetGate);
        Assert.Contains(1, judge.RecentlyChanged);
        Assert.False(judge.Participations.Single().IsEliminated());
        Assert.False(visitor.GetRequiredService<IVetGateAccess>().CanRecordVetGate);
        Assert.Empty(await api.ReadHandouts(eventId));
    }

    [Fact]
    public async Task Record_WhenTimesAndSnapshotsFollow_ShouldKeepTheExam()
    {
        const int eventId = 2210;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        await api.Create(IntegrationPayloadFactory.Operator(eventId, userId, id: eventId));
        await using var judge = await ConnectJudge(@event);
        await using var ui = await ConnectUi(@event, cookie);
        await Record(ui, new VetGateExam(heartRate: 60));

        var phase = (await api.ReadParticipation(eventId, eventId * 10)).Phases.First();
        await judge
            .GetRequiredService<IKrudFormService<PhaseUpdateModel>>()
            .Update(new PhaseUpdateModel(phase) { ArriveTime = START.AddMinutes(30) });
        await ui.Publish(
            new SnapshotGroup(
                [new UiSnapshot(1, "Rider", "Rider", new Timestamp(START.AddMinutes(35)))],
                SnapshotType.Present
            )
        );

        var stored = (await api.ReadParticipation(eventId, eventId * 10)).Phases.First();
        Assert.NotNull(stored.PresentTime);
        Assert.Equal(60, stored.VetGate?.HeartRate);
    }

    [Fact]
    public async Task Record_WhenTimesFollow_ShouldKeepWhoRecordedIt()
    {
        const int eventId = 2216;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        await api.Create(
            IntegrationPayloadFactory.Official(eventId, userId, id: eventId, OfficialRole.VeterinaryWriter)
        );
        await using var judge = await ConnectJudge(@event);
        await using var ui = await ConnectUi(@event, cookie);
        await Record(ui, new VetGateExam(heartRate: 60));

        var phase = (await api.ReadParticipation(eventId, eventId * 10)).Phases.First();
        await judge
            .GetRequiredService<IKrudFormService<PhaseUpdateModel>>()
            .Update(new PhaseUpdateModel(phase) { ArriveTime = START.AddMinutes(30) });

        var stored = (await api.ReadParticipation(eventId, eventId * 10)).Phases.First();
        Assert.NotNull(stored.ArriveTime);
        Assert.Equal(userId, stored.VetGateWriterId);
    }

    [Fact]
    public async Task Record_WhenTwoPeopleHaveTheGateOpen_ShouldKeepTheFindingsOfBoth()
    {
        const int eventId = 2214;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        await using var judge = await ConnectJudge(@event);
        var participation = judge.Participations.Single();
        var phase = participation.Phases.First();
        var forms = judge.GetRequiredService<IKrudFormService<VetGateFormModel>>();
        var first = new VetGateFormModel(participation.Id, phase) { HeartRate = 60 };
        var second = new VetGateFormModel(participation.Id, phase) { Gait = VetGateScore.B };

        await forms.Update(first);
        await forms.Update(second);

        Assert.Equal(new VetGateExam(heartRate: 60, gait: VetGateScore.B), await ReadExam(api, eventId));
    }

    [Fact]
    public async Task Record_WhenFindingIsCleared_ShouldRemoveOnlyThatOne()
    {
        const int eventId = 2215;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        await using var judge = await ConnectJudge(@event);
        var participation = judge.Participations.Single();
        var forms = judge.GetRequiredService<IKrudFormService<VetGateFormModel>>();
        await forms.Update(
            new VetGateFormModel(participation.Id, participation.Phases.First())
            {
                HeartRate = 60,
                Gait = VetGateScore.B,
            }
        );

        await forms.Update(
            new VetGateFormModel(participation.Id, judge.Participations.Single().Phases.First()) { Gait = null }
        );

        Assert.Equal(new VetGateExam(heartRate: 60), await ReadExam(api, eventId));
    }

    [Fact]
    public async Task Record_WhenManagerUsesJudge_ShouldBeOfferedAndSaved()
    {
        const int eventId = 2211;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        await using var judge = await ConnectJudge(@event);
        var participation = judge.Participations.Single();

        await judge
            .GetRequiredService<IKrudFormService<VetGateFormModel>>()
            .Update(new VetGateFormModel(participation.Id, participation.Phases.First()) { HeartRate = 60 });

        Assert.True(judge.GetRequiredService<IVetGateAccess>().CanRecordVetGate);
        Assert.Equal(60, (await ReadExam(api, eventId))?.HeartRate);
    }

    [Fact]
    public async Task AccessLevel_WhenVeterinaryWriter_ShouldNotIncludeSnapshots()
    {
        const int eventId = 2212;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        var (cookie, userId) = await SignIn();
        await api.Create(
            IntegrationPayloadFactory.Official(eventId, userId, id: eventId, OfficialRole.VeterinaryWriter)
        );

        await using var ui = await ConnectUi(@event, cookie);

        Assert.Equal(UiAccessLevel.VeterinaryWriter, ui.AccessLevel);
    }

    [Fact]
    public async Task Selected_WhenParticipationIsEliminated_ShouldStillBeShown()
    {
        const int eventId = 2213;
        using var api = new NoTimingApiDriver(_fixture);
        var @event = await CreateEvent(api, eventId);
        await using var judge = await ConnectJudge(@event);
        await judge.GetRequiredService<IParticipationRepository>().Retire(eventId * 10);
        await using var visitor = await ConnectUi(@event, cookie: null);
        var context = visitor.GetRequiredService<IParticipationContext>();

        context.Selected = Assert.Single(visitor.GetRequiredService<ChangeListener<Participation>>().Cache);

        Assert.True(context.Selected?.IsEliminated());
    }

    static async Task Record(UiDriver ui, VetGateExam exam)
    {
        var participation = Assert.Single(ui.GetRequiredService<ChangeListener<Participation>>().Cache);
        var model = new VetGateFormModel(participation.Id, participation.Phases.First())
        {
            HeartRate = exam.HeartRate,
            Gait = exam.Gait,
            Remarks = exam.Remarks,
            Result = exam.Result,
            VetInitials = exam.VetInitials,
        };
        await ui.GetRequiredService<IKrudFormService<VetGateFormModel>>().Update(model);
    }

    static async Task<VetGateExam?> ReadExam(NoTimingApiDriver api, int eventId)
    {
        return (await api.ReadParticipation(eventId, eventId * 10)).Phases.First().VetGate;
    }

    static async Task<EventInformation> CreateEvent(NoTimingApiDriver api, int eventId)
    {
        var @event = IntegrationPayloadFactory.EventInformation(eventId);
        await api.Create(@event);
        await api.Create(
            IntegrationPayloadFactory.TwoPhaseParticipation(eventId, 1, id: eventId * 10, startTime: START)
        );
        return @event;
    }

    static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTimeOffset.UtcNow.Add(TIMEOUT);
        while (!condition() && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(100);
        }

        Assert.True(condition());
    }

    // Every test uses its own event, so one account can have another role in each. The host limits new accounts.
    async Task<(string Cookie, int UserId)> SignIn()
    {
        var cookie = await _fixture.SignInAsync(PERSON);
        var userId = await new MongoAccess(_fixture.MongoConnectionString).UserIdByEmailAsync(PERSON.Email);
        return (cookie, userId);
    }

    async Task<UiDriver> ConnectUi(EventInformation @event, string? cookie)
    {
        var ui = new UiDriver(_fixture.NoTimingBaseUrl, cookie, "VetGateUi");
        await ui.Start();
        await ui.Connect(@event);
        await ui.GetRequiredService<IParticipationContext>().Load();
        return ui;
    }

    async Task<JudgeDriver> ConnectJudge(EventInformation @event)
    {
        var judge = new JudgeDriver(_fixture.NoTimingBaseUrl, await _fixture.SignInManagerAsync());
        await judge.Start();
        await judge.Connect(@event);
        await judge.GetRequiredService<IParticipationContext>().Load();
        return judge;
    }
}
