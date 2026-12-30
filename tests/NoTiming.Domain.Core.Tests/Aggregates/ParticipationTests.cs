using NC.Domain.Exceptions;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Objects.Payloads;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Domain.Core.Tests.Aggregates;

public sealed class ParticipationTests
{
    [Fact]
    public void Process_WhenArriveTimeIsFirstRecorded_ShouldRaiseParticipationArrived()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start);

        participation.Process(
            new Snapshot(1, SnapshotType.Arrive, SnapshotMethod.Manual, new Timestamp(start.AddHours(1)))
        );

        Assert.Contains(participation.DequeueDomainEvents(), x => x is ParticipationArrived);
    }

    [Fact]
    public void Process_WhenPresentTimeIsRecordedAfterArrive_ShouldNotRaiseParticipationArrived()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start);
        participation.Process(
            new Snapshot(1, SnapshotType.Arrive, SnapshotMethod.Manual, new Timestamp(start.AddHours(1)))
        );
        participation.DequeueDomainEvents();

        participation.Process(
            new Snapshot(
                1,
                SnapshotType.Present,
                SnapshotMethod.Manual,
                new Timestamp(start.AddHours(1).AddMinutes(10))
            )
        );

        Assert.DoesNotContain(participation.DequeueDomainEvents(), x => x is ParticipationArrived);
    }

    [Fact]
    public void Process_WhenArriveIsRecordedInNextPhase_ShouldSelectNextPhaseAndRaiseParticipationArrived()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var firstArrive = start.AddHours(1);
        var firstPresent = firstArrive.AddMinutes(10);
        var secondStart = firstPresent.AddMinutes(40);
        var secondArrive = secondStart.AddMinutes(31);
        var participation = CreateParticipation(
            start,
            CreatePhase(start, firstArrive, firstPresent, id: 1),
            CreatePhase(secondStart, id: 2)
        );

        var result = participation.Process(
            new Snapshot(1, SnapshotType.Arrive, SnapshotMethod.Manual, new Timestamp(secondArrive))
        );

        Assert.Equal(SnapshotResultType.Applied, result.Type);
        Assert.Equal(2, participation.Phases.Current.Id);
        Assert.Contains(participation.DequeueDomainEvents(), x => x is ParticipationArrived);
    }

    [Fact]
    public void Update_WhenPhaseIsNotCurrent_ShouldNotRaiseParticipationArrived()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var firstArrive = start.AddHours(1);
        var firstPresent = firstArrive.AddMinutes(10);
        var secondStart = firstPresent.AddMinutes(40);
        var participation = CreateParticipation(
            start,
            CreatePhase(start, firstArrive, firstPresent, id: 1),
            CreatePhase(secondStart, id: 2)
        );

        participation.Update(new PhaseState(2, secondStart, secondStart.AddMinutes(45), null, null));

        Assert.Equal(1, participation.Phases.Current.Id);
        Assert.DoesNotContain(participation.DequeueDomainEvents(), x => x is ParticipationArrived);
    }

    [Fact]
    public void RecordVetGate_WhenPhaseHasNoExam_ShouldSetItOnThatPhaseOnly()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start, CreatePhase(start, id: 1), CreatePhase(start, id: 2));
        var exam = new VetGateExam(heartRate: 60);

        participation.RecordVetGate(2, exam);

        Assert.Equal([null, exam], participation.Phases.Select(x => x.VetGate));
    }

    [Fact]
    public void RecordVetGate_WhenPhaseHasAnExam_ShouldReplaceIt()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start, CreatePhase(start, id: 1));
        participation.RecordVetGate(1, new VetGateExam(heartRate: 60, gait: VetGateScore.B));
        var corrected = new VetGateExam(heartRate: 62);

        participation.RecordVetGate(1, corrected);

        Assert.Equal(corrected, participation.Phases.Single().VetGate);
    }

    [Fact]
    public void RecordVetGate_WhenEveryFindingIsCleared_ShouldLeaveNoExam()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start, CreatePhase(start, id: 1));
        participation.RecordVetGate(1, new VetGateExam(heartRate: 60));

        participation.RecordVetGate(1, new VetGateExam());

        Assert.Null(participation.Phases.Single().VetGate);
    }

    [Fact]
    public void RecordVetGate_WhenResultIsFail_ShouldNotEliminate()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(
            start,
            CreatePhase(start, start.AddHours(1), start.AddHours(1).AddMinutes(10), id: 1)
        );

        participation.RecordVetGate(
            1,
            new VetGateExam(heartRate: 70, result: VetGateResult.Fail, vetInitials: "AB")
        );

        Assert.False(participation.IsEliminated());
        Assert.Empty(participation.DequeueDomainEvents());
    }

    [Fact]
    public void RecordVetGate_WhenPhaseIsNotInTheParticipation_ShouldBeRefused()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start, CreatePhase(start, id: 1));

        Assert.Throws<DomainException>(() => participation.RecordVetGate(9, new VetGateExam(heartRate: 60)));
    }

    [Fact]
    public void Update_WhenPhaseHasAnExam_ShouldKeepIt()
    {
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = CreateParticipation(start, CreatePhase(start, id: 1));
        var exam = new VetGateExam(heartRate: 60);
        participation.RecordVetGate(1, exam);

        participation.Update(new PhaseState(1, start, start.AddHours(1), null, null));

        Assert.Equal(exam, participation.Phases.Single().VetGate);
    }

    static Participation CreateParticipation(DateTimeOffset start, params Phase[] phases)
    {
        const int number = 1;
        var country = new Country(number, "Bulgaria", "BG", "BUL", "bg-BG");
        var athlete = new Athlete("Athlete", null, country, null, null, number);
        var horse = new Horse("Horse", null, null, number);
        var combination = new Combination(number, athlete, horse, null, "20", null, number);
        var phaseList = phases.Length == 0 ? [CreatePhase(start)] : phases;

        return new Participation(
            ParticipationCategory.Senior,
            new Competition("Competition", false),
            combination,
            new PhaseCollection(phaseList),
            null,
            eventId: 1
        );
    }

    static Phase CreatePhase(
        DateTimeOffset start,
        DateTimeOffset? arrive = null,
        DateTimeOffset? present = null,
        int? id = null
    )
    {
        return new Phase(
            "",
            20,
            40,
            40,
            false,
            null,
            new Timestamp(start),
            CreateTimestamp(arrive),
            CreateTimestamp(present),
            null,
            false,
            false,
            false,
            id
        );
    }

    static Timestamp? CreateTimestamp(DateTimeOffset? timestamp)
    {
        return timestamp == null ? null : new Timestamp(timestamp.Value);
    }

    sealed class PhaseState : IPhaseState
    {
        public PhaseState(
            int id,
            DateTimeOffset? startTime,
            DateTimeOffset? arriveTime,
            DateTimeOffset? presentTime,
            DateTimeOffset? representTime
        )
        {
            Id = id;
            StartTime = startTime;
            ArriveTime = arriveTime;
            PresentTime = presentTime;
            RepresentTime = representTime;
        }

        public int Id { get; }
        public DateTimeOffset? StartTime { get; }
        public DateTimeOffset? ArriveTime { get; }
        public DateTimeOffset? PresentTime { get; }
        public DateTimeOffset? RepresentTime { get; }
    }
}
