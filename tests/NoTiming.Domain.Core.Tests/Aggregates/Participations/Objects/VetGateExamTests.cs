using NC.Domain.Exceptions;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;

namespace NoTiming.Domain.Core.Tests.Aggregates.Participations.Objects;

public sealed class VetGateExamTests
{
    [Theory]
    [InlineData(VetGateExam.MIN_HEART_RATE)]
    [InlineData(VetGateExam.MAX_HEART_RATE)]
    public void Constructor_WhenHeartRateIsAtALimit_ShouldKeepIt(int heartRate)
    {
        Assert.Equal(heartRate, new VetGateExam(heartRate: heartRate).HeartRate);
    }

    [Theory]
    [InlineData(VetGateExam.MIN_HEART_RATE - 1)]
    [InlineData(VetGateExam.MAX_HEART_RATE + 1)]
    public void Constructor_WhenHeartRateIsOutOfRange_ShouldNameTheField(int heartRate)
    {
        AssertRefused(nameof(VetGateExam.HeartRate), () => new VetGateExam(heartRate: heartRate));
        AssertRefused(nameof(VetGateExam.SecondHeartRate), () => new VetGateExam(secondHeartRate: heartRate));
        AssertRefused(nameof(VetGateExam.HeartRateAfterTrot), () => new VetGateExam(heartRateAfterTrot: heartRate));
        AssertRefused(
            nameof(VetGateExam.ReinspectionHeartRate),
            () => new VetGateExam(reinspectionHeartRate: heartRate)
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Constructor_WhenSecondsAreOutOfRange_ShouldNameTheField(int seconds)
    {
        AssertRefused(nameof(VetGateExam.CapillaryRefill), () => new VetGateExam(capillaryRefill: seconds));
        AssertRefused(nameof(VetGateExam.SkinTurgor), () => new VetGateExam(skinTurgor: seconds));
    }

    [Fact]
    public void Constructor_WhenScoreIsNotOnTheCard_ShouldNameTheField()
    {
        AssertRefused(nameof(VetGateExam.GirthBackWithers), () => new VetGateExam(girthBackWithers: VetGateScore.D));
        AssertRefused(nameof(VetGateExam.MuscleTone), () => new VetGateExam(muscleTone: VetGateScore.D));
        AssertRefused(nameof(VetGateExam.Gait), () => new VetGateExam(gait: VetGateScore.D));
    }

    [Fact]
    public void Constructor_WhenMembranesAndGutSoundsAreD_ShouldKeepThem()
    {
        var exam = new VetGateExam(mucousMembranes: VetGateScore.D, gutSounds: VetGateScore.D);

        Assert.Equal((VetGateScore.D, VetGateScore.D), (exam.MucousMembranes, exam.GutSounds));
    }

    [Fact]
    public void Constructor_WhenResultIsNeitherPassNorFail_ShouldNameTheResult()
    {
        AssertRefused(
            nameof(VetGateExam.Result),
            () => new VetGateExam(heartRate: 60, result: (VetGateResult)7, vetInitials: "AB")
        );
    }

    [Fact]
    public void Constructor_WhenResultIsGivenWithoutHeartRate_ShouldNameTheHeartRate()
    {
        AssertRefused(
            nameof(VetGateExam.HeartRate),
            () => new VetGateExam(result: VetGateResult.Pass, vetInitials: "AB")
        );
    }

    [Fact]
    public void Constructor_WhenResultIsGivenWithoutInitials_ShouldNameTheInitials()
    {
        AssertRefused(
            nameof(VetGateExam.VetInitials),
            () => new VetGateExam(heartRate: 60, result: VetGateResult.Fail, vetInitials: " ")
        );
    }

    [Fact]
    public void CardiacRecovery_WhenMeasuredAfterTrot_ShouldBeTheDifference()
    {
        Assert.Equal(4, new VetGateExam(heartRate: 60, heartRateAfterTrot: 64).CardiacRecovery);
    }

    [Fact]
    public void CardiacRecovery_WhenPresentedTwice_ShouldCompareWithTheSecondPresentation()
    {
        var exam = new VetGateExam(heartRate: 68, secondHeartRate: 60, heartRateAfterTrot: 58);

        Assert.Equal(-2, exam.CardiacRecovery);
    }

    [Fact]
    public void CardiacRecovery_WhenNotMeasuredAfterTrot_ShouldBeMissing()
    {
        Assert.Null(new VetGateExam(heartRate: 60).CardiacRecovery);
    }

    [Fact]
    public void IsEmpty_WhenOnlyBlankTextIsGiven_ShouldBeTrue()
    {
        Assert.True(new VetGateExam(remarks: " ", vetInitials: "").IsEmpty);
    }

    [Fact]
    public void IsEmpty_WhenOneFindingIsGiven_ShouldBeFalse()
    {
        Assert.False(new VetGateExam(gait: VetGateScore.A).IsEmpty);
    }

    static void AssertRefused(string property, Func<VetGateExam> create)
    {
        Assert.Equal(property, Assert.Throws<DomainPropertyException>(create).Property);
    }
}
