using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Application.Tests.Core.Models;

public sealed class VetGateExamModelTests
{
    [Fact]
    public void Merge_WhenBothChangedTheSameFinding_ShouldTakeTheLaterSave()
    {
        var original = new VetGateExamModel { HeartRate = 60 };
        var edited = new VetGateExamModel { HeartRate = 56 };
        var current = new VetGateExamModel { HeartRate = 64 };

        var merged = VetGateExamModel.Merge(original, edited, current);

        Assert.Equal(56, merged.HeartRate);
    }
}
