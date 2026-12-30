using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Objects.TrackRecords;
using NoTiming.Domain.Enums;
using static NoTiming.Domain.Core.Tests.Objects.TrackRecords.Harness.TrackRecordTestData;

namespace NoTiming.Domain.Core.Tests.Objects.TrackRecords;

public sealed class TrackRecordTests
{
    [Fact]
    public void Create_WhenAthleteCompetedInSeveralEvents_ShouldListTheirRidesNewestFirst()
    {
        var athlete = Athlete(7, "Rider");
        var older = Participation(1, 10, Morning(2024, 5, 1), athlete);
        var other = Participation(2, 10, Morning(2024, 5, 1));
        var newer = Participation(3, 20, Morning(2025, 5, 1), athlete);

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            7,
            null,
            [Event(10, Morning(2024, 5, 1)), Event(20, Morning(2025, 5, 1))],
            [Ranking(1, 10, [(older, 1), (other, 2)]), Ranking(2, 20, [(newer, 1)])]
        );

        Assert.Equal([3, 1], record!.Entries.Select(x => x.Participation.Id));
        Assert.Equal([20, 10], record.Entries.Select(x => x.Event.Id));
    }

    [Fact]
    public void Create_WhenHorse_ShouldListRidesOfThatHorse()
    {
        // The athlete has the same id as the horse, and is not the one asked for.
        var ride = Participation(1, 10, Morning(2024, 5, 1), Athlete(8, "Rider"), Horse(7, "Horse"));
        var other = Participation(2, 10, Morning(2024, 5, 1), Athlete(7, "Other"), Horse(9, "Other"));

        var record = TrackRecord.Create(
            TrackRecordKind.Horse,
            7,
            null,
            [Event(10, Morning(2024, 5, 1))],
            [Ranking(1, 10, [(ride, 1), (other, 2)])]
        );

        Assert.Equal(1, Assert.Single(record!.Entries).Participation.Id);
        Assert.Equal("Horse", record.Subject.Name);
    }

    [Fact]
    public void Create_WhenRideIsInTwoRankings_ShouldGiveOneEntryWithBothPlacings()
    {
        var ride = Participation(1, 10, Morning(2024, 5, 1), Athlete(7, "Rider"));
        var other = Participation(2, 10, Morning(2024, 5, 1));

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            7,
            null,
            [Event(10, Morning(2024, 5, 1))],
            [
                Ranking(1, 10, [(other, 1), (ride, 2)]),
                Ranking(2, 10, [(ride, 1)], ParticipationCategory.JuniorOrYoungAdult),
            ]
        );

        var entry = Assert.Single(record!.Entries);
        Assert.Equal(
            [(ParticipationCategory.Senior, 2), (ParticipationCategory.JuniorOrYoungAdult, 1)],
            entry.Placings.Select(x => (x.Category, x.Rank))
        );
    }

    [Fact]
    public void Create_WhenPlacingsAreNotStored_ShouldPlaceByResult()
    {
        var ride = Participation(1, 10, Morning(2024, 5, 1), Athlete(7, "Rider"), minutes: 90);
        var faster = Participation(2, 10, Morning(2024, 5, 1), minutes: 60);

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            7,
            null,
            [Event(10, Morning(2024, 5, 1))],
            [Ranking(1, 10, [(ride, null), (faster, null)])]
        );

        Assert.Equal(2, Assert.Single(Assert.Single(record!.Entries).Placings).Rank);
    }

    [Fact]
    public void Create_WhenRideIsEliminated_ShouldHaveNoPlacing()
    {
        var athlete = Athlete(7, "Rider");
        var ride = Participation(1, 10, Morning(2024, 5, 1), athlete, eliminated: new Retired());

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            7,
            null,
            [Event(10, Morning(2024, 5, 1))],
            [Ranking(1, 10, [(ride, 5)])]
        );

        Assert.Empty(Assert.Single(record!.Entries).Placings);
    }

    [Fact]
    public void Create_WhenEventIsNotGiven_ShouldLeaveOutItsRides()
    {
        var athlete = Athlete(7, "Rider");
        var past = Participation(1, 10, Morning(2024, 5, 1), athlete);
        var running = Participation(2, 20, Morning(2025, 5, 1), athlete);

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            7,
            null,
            [Event(10, Morning(2024, 5, 1))],
            [Ranking(1, 10, [(past, 1)]), Ranking(2, 20, [(running, 1)])]
        );

        Assert.Equal(1, Assert.Single(record!.Entries).Participation.Id);
    }

    [Fact]
    public void Create_WhenIdIsMissingInOldEvents_ShouldTellAthletesApartByName()
    {
        var ride = Participation(1, 10, Morning(2024, 5, 1), Athlete(0, "First  Rider"));
        var other = Participation(2, 10, Morning(2024, 5, 1), Athlete(0, "Second Rider"));

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            0,
            "first rider",
            [Event(10, Morning(2024, 5, 1))],
            [Ranking(1, 10, [(ride, 1), (other, 2)])]
        );

        Assert.Equal(1, Assert.Single(record!.Entries).Participation.Id);
    }

    [Fact]
    public void Create_WhenNobodyMatches_ShouldReturnNull()
    {
        var ride = Participation(1, 10, Morning(2024, 5, 1));

        var record = TrackRecord.Create(
            TrackRecordKind.Athlete,
            7,
            null,
            [Event(10, Morning(2024, 5, 1))],
            [Ranking(1, 10, [(ride, 1)])]
        );

        Assert.Null(record);
    }
}
