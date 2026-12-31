using NC.Serialization.JSON;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Application.Tests.Core.Models;

public sealed class PhaseModelTests
{
    [Fact]
    public void MapToEntity_WhenPhaseHasAnExam_ShouldKeepEveryFinding()
    {
        var exam = new VetGateExam(
            heartRate: 66,
            secondHeartRate: 60,
            heartRateAfterTrot: 62,
            mucousMembranes: VetGateScore.D,
            capillaryRefill: 2,
            skinTurgor: 3,
            gutSounds: VetGateScore.C,
            girthBackWithers: VetGateScore.B,
            muscleTone: VetGateScore.A,
            gait: VetGateScore.C,
            remarks: "Girth gall",
            reinspectionHeartRate: 56,
            result: VetGateResult.Pass,
            vetInitials: "AB"
        );

        var sent = PhaseModel.MapFrom(Phase(exam)).ToJson().FromJson<PhaseModel>();

        Assert.Equal(exam, sent.MapToEntity().VetGate);
    }

    [Fact]
    public void MapToEntity_WhenPhaseHasAnExam_ShouldKeepItsWriter()
    {
        var phase = Phase(new VetGateExam(heartRate: 60), writerId: 7);

        var sent = PhaseModel.MapFrom(phase).ToJson().FromJson<PhaseModel>();

        Assert.Equal(7, sent.MapToEntity().VetGateWriterId);
    }

    [Fact]
    public void MapToEntity_WhenPhaseHasNoExam_ShouldHaveNone()
    {
        Assert.Null(PhaseModel.MapFrom(Phase(null)).MapToEntity().VetGate);
    }

    static Phase Phase(VetGateExam? exam, int? writerId = null)
    {
        var start = new Timestamp(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        return new Phase(
            "",
            20,
            40,
            40,
            false,
            null,
            start,
            null,
            null,
            null,
            false,
            false,
            false,
            5,
            vetGate: exam,
            vetGateWriterId: writerId
        );
    }
}
