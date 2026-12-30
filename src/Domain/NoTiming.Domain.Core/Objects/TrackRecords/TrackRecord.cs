using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Domain.Core.Objects.TrackRecords;

/// <summary>Every ride of one athlete or horse, newest first.</summary>
public sealed record TrackRecord
{
    /// <summary>
    /// Picks the rides of the athlete or horse out of the rankings. A ride counts only if its event is among the given events.
    /// </summary>
    /// <param name="name">Needed only when the id is 0. See <see cref="TrackRecordSubject.IsRideOf"/>.</param>
    /// <returns>Null when there is no such ride.</returns>
    public static TrackRecord? Create(
        TrackRecordKind kind,
        int id,
        string? name,
        IEnumerable<EventInformation> events,
        IEnumerable<Ranking> rankings
    )
    {
        var eventsById = events.ToDictionary(x => x.Id);
        var entries = rankings
            .Where(x => eventsById.ContainsKey(x.EventId))
            .SelectMany(ranking =>
                new Result(ranking)
                    .Entries.Where(x => TrackRecordSubject.IsRideOf(kind, id, name, x.Participation))
                    .Select(x => (Ranking: ranking, x.Participation, x.Rank))
            )
            .GroupBy(x => x.Participation.Id)
            .Select(ride =>
            {
                var participation = ride.First().Participation;
                // As in the ranking documents, an eliminated ride has no place.
                var placings = ride.Where(x => x.Rank != null && !participation.IsEliminated())
                    .Select(x => new TrackRecordPlacing(x.Ranking.Name, x.Ranking.Category, x.Rank!.Value));
                return new TrackRecordEntry(eventsById[participation.EventId], participation, placings);
            })
            .ToList();

        var subject = TrackRecordSubject.ReadAll(kind, entries.Select(x => x.Participation)).SingleOrDefault();
        return subject == null ? null : new TrackRecord(subject, entries);
    }

    public TrackRecord(TrackRecordSubject subject, IEnumerable<TrackRecordEntry> entries)
    {
        Subject = subject;
        Entries = entries
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.Participation.Phases.First().StartTime?._stamp)
            .ToList();
    }

    public TrackRecordSubject Subject { get; }
    public IReadOnlyList<TrackRecordEntry> Entries { get; }
}
