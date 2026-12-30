using NoTiming.Domain.Core.Objects.TrackRecords;
using static NoTiming.Domain.Core.Tests.Objects.TrackRecords.Harness.TrackRecordTestData;

namespace NoTiming.Domain.Core.Tests.Objects.TrackRecords;

public sealed class TrackRecordSubjectTests
{
    [Fact]
    public void ReadAll_WhenSameAthleteIsInSeveralRides_ShouldGiveOneSubjectNamedAsInTheNewest()
    {
        var newer = Participation(2, 20, Morning(2025, 5, 1), Athlete(7, "New Name"));
        var older = Participation(1, 10, Morning(2024, 5, 1), Athlete(7, "Old Name", feiId: "10001"));

        var subject = Assert.Single(TrackRecordSubject.ReadAll(TrackRecordKind.Athlete, [older, newer]));

        Assert.Equal((7, "New Name"), (subject.Id, subject.Name));
        Assert.Equal("10001", subject.FeiId);
    }

    [Fact]
    public void ReadAll_WhenIdIsMissing_ShouldKeepDifferentNamesApart()
    {
        var first = Participation(1, 10, Morning(2024, 5, 1), Athlete(0, "First"));
        var second = Participation(2, 10, Morning(2024, 5, 1), Athlete(0, "Second"));
        var again = Participation(3, 20, Morning(2023, 5, 1), Athlete(0, " first "));

        var subjects = TrackRecordSubject.ReadAll(TrackRecordKind.Athlete, [first, second, again]);

        Assert.Equal(["First", "Second"], subjects.Select(x => x.Name));
    }

    [Theory]
    [InlineData("иван")]
    [InlineData("Ivanov")]
    [InlineData("  petrov ")]
    [InlineData("0001")]
    public void Matches_WhenTermIsPartOfAnyNameOrFeiId_ShouldBeTrue(string term)
    {
        var newer = Participation(2, 20, Morning(2025, 5, 1), Athlete(7, "Иван", "Ivan Ivanov", "10001"));
        var older = Participation(1, 10, Morning(2024, 5, 1), Athlete(7, "Ivan Petrov"));
        var subject = Assert.Single(TrackRecordSubject.ReadAll(TrackRecordKind.Athlete, [older, newer]));

        Assert.True(subject.Matches(term));
    }

    [Fact]
    public void Matches_WhenTermIsInNoNameOrFeiId_ShouldBeFalse()
    {
        var ride = Participation(1, 10, Morning(2024, 5, 1), horse: Horse(7, "Horse", feiId: "107AB12"));
        var subject = Assert.Single(TrackRecordSubject.ReadAll(TrackRecordKind.Horse, [ride]));

        Assert.False(subject.Matches("Pony"));
    }
}
