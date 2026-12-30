using NoTiming.Domain.Core.Objects.TrackRecords;
using static NoTiming.Domain.Core.Tests.Objects.TrackRecords.Harness.TrackRecordTestData;

namespace NoTiming.Domain.Core.Tests.Objects.TrackRecords;

public sealed class TrackRecordEntryTests
{
    [Fact]
    public void Date_WhenRideIsOnSecondDay_ShouldBeTheDayOfTheRide()
    {
        // 22:30 UTC on the first day is 01:30 on the second day in Sofia.
        var start = new DateTimeOffset(2024, 5, 1, 22, 30, 0, TimeSpan.Zero);

        var entry = new TrackRecordEntry(Event(10, Morning(2024, 5, 1), days: 3), Participation(1, 10, start), []);

        Assert.Equal(new DateOnly(2024, 5, 2), entry.Date);
    }

    [Fact]
    public void Date_WhenRideHasNoStart_ShouldBeTheFirstDayOfTheEvent()
    {
        var entry = new TrackRecordEntry(Event(10, Morning(2024, 5, 1), days: 3), Participation(1, 10, null), []);

        Assert.Equal(new DateOnly(2024, 5, 1), entry.Date);
    }
}
