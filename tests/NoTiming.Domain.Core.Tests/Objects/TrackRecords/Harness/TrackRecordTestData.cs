using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Objects;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Domain.Core.Tests.Objects.TrackRecords.Harness;

internal static class TrackRecordTestData
{
    static readonly Country BULGARIA = new(1, "Bulgaria", "BG", "BUL", "bg-BG");

    /// <summary>Eight in the morning in Sofia, where the events are held.</summary>
    public static DateTimeOffset Morning(int year, int month, int day)
    {
        return new DateTimeOffset(year, month, day, 5, 0, 0, TimeSpan.Zero);
    }

    public static EventInformation Event(int id, DateTimeOffset start, int days = 1)
    {
        return new EventInformation(
            BULGARIA,
            $"Event {id}",
            "Location",
            new EventSpan(start, start.AddDays(days - 1), "Europe/Sofia"),
            null,
            id
        );
    }

    public static Athlete Athlete(int id, string name, string? nameEnglish = null, string? feiId = null)
    {
        return new Athlete(name, nameEnglish, BULGARIA, null, feiId, id);
    }

    public static Horse Horse(int id, string name, string? nameEnglish = null, string? feiId = null)
    {
        return new Horse(name, nameEnglish, feiId, id);
    }

    public static Participation Participation(
        int id,
        int eventId,
        DateTimeOffset? start,
        Athlete? athlete = null,
        Horse? horse = null,
        int minutes = 60,
        Eliminated? eliminated = null
    )
    {
        var phase = new Phase(
            "GATE1",
            20,
            40,
            null,
            true,
            null,
            Timestamp.Create(start),
            Timestamp.Create(start?.AddMinutes(minutes)),
            Timestamp.Create(start?.AddMinutes(minutes + 5)),
            null,
            false,
            false,
            false
        );
        var combination = new Combination(
            id,
            athlete ?? Athlete(1000 + id, $"Athlete {id}"),
            horse ?? Horse(2000 + id, $"Horse {id}"),
            null,
            "20",
            null,
            id
        );
        return new Participation(
            ParticipationCategory.Senior,
            new Competition("Competition", false),
            combination,
            new PhaseCollection([phase]),
            eliminated,
            eventId,
            id
        );
    }

    public static Ranking Ranking(
        int id,
        int eventId,
        IEnumerable<(Participation Participation, int? Rank)> entries,
        ParticipationCategory category = ParticipationCategory.Senior
    )
    {
        return new Ranking(
            $"Ranking {id}",
            false,
            category,
            null,
            null,
            null,
            null,
            null,
            entries.Select(x => new RankingEntry(x.Participation, x.Rank, false)),
            eventId,
            id
        );
    }
}
