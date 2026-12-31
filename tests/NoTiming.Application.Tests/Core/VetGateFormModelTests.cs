using NC.Domain.Exceptions;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Application.Tests.Core;

public sealed class VetGateFormModelTests
{
    [Fact]
    public void ToExam_WhenPhaseHasAnExam_ShouldReturnTheSameExam()
    {
        var exam = FullExam();

        Assert.Equal(exam, new VetGateFormModel(1, Phase(exam)).ToExam());
    }

    [Fact]
    public void ToExam_WhenFindingIsNotAllowed_ShouldNameTheFormField()
    {
        var model = new VetGateFormModel(1, Phase()) { SecondHeartRate = 1 };

        var exception = Assert.Throws<DomainPropertyException>(model.ToExam);

        Assert.Equal(nameof(VetGateFormModel.SecondHeartRate), exception.Property);
    }

    [Fact]
    public void Refresh_WhenNothingWasEntered_ShouldShowTheSavedExam()
    {
        var model = new VetGateFormModel(1, Phase());

        model.Refresh(Phase(new VetGateExam(heartRate: 60)));

        Assert.Equal(60, model.HeartRate);
    }

    [Fact]
    public void Refresh_WhenFindingsWereEntered_ShouldKeepThemAndTakeTheTimes()
    {
        var model = new VetGateFormModel(1, Phase()) { HeartRate = 58 };
        var arrived = Phase(new VetGateExam(heartRate: 60));

        model.Refresh(arrived);

        Assert.Equal(58, model.HeartRate);
        Assert.Same(arrived, model.Phase);
    }

    [Fact]
    public void Refresh_WhenAnotherPersonSavedAnotherFinding_ShouldShowBoth()
    {
        var model = new VetGateFormModel(1, Phase()) { Gait = VetGateScore.B };

        model.Refresh(Phase(new VetGateExam(heartRate: 60)));

        Assert.Equal(new VetGateExam(heartRate: 60, gait: VetGateScore.B), model.ToExam());
    }

    [Fact]
    public void Refresh_WhenNothingWasSavedMeanwhile_ShouldLeaveTheEnteredTextAsTyped()
    {
        var model = new VetGateFormModel(1, Phase()) { Remarks = "Slightly " };

        model.Refresh(Phase());

        Assert.Equal("Slightly ", model.Remarks);
    }

    [Fact]
    public void Refresh_WhenFindingWasClearedHere_ShouldStayCleared()
    {
        var model = new VetGateFormModel(1, Phase(new VetGateExam(heartRate: 60))) { HeartRate = null };

        model.Refresh(Phase(new VetGateExam(heartRate: 60, gait: VetGateScore.B)));

        Assert.Equal(new VetGateExam(gait: VetGateScore.B), model.ToExam());
    }

    static VetGateExam FullExam()
    {
        return new VetGateExam(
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
            result: VetGateResult.Fail,
            vetInitials: "AB"
        );
    }

    static Phase Phase(VetGateExam? exam = null)
    {
        var start = new Timestamp(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        return new Phase("", 20, 40, 40, false, null, start, null, null, null, false, false, false, 5, vetGate: exam);
    }
}
