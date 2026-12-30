using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Domain.Core.Objects.TrackRecords;

/// <summary>One ride: a participation in a past event, with its place in every ranking it counts in.</summary>
public sealed record TrackRecordEntry
{
    public TrackRecordEntry(
        EventInformation eventInformation,
        Participation participation,
        IEnumerable<TrackRecordPlacing> placings
    )
    {
        Event = eventInformation;
        Participation = participation;
        Placings = placings.ToList();
        Date = ReadDate(eventInformation.EventSpan, participation);
    }

    public EventInformation Event { get; }
    public Participation Participation { get; }
    public IReadOnlyList<TrackRecordPlacing> Placings { get; }

    /// <summary>The day the ride started, where the event was held.</summary>
    public DateOnly Date { get; }

    static DateOnly ReadDate(EventSpan span, Participation participation)
    {
        var start = participation.Phases.First().StartTime?._stamp ?? span.StartDay;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(span.TimeZoneId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(start, zone).DateTime);
    }
}
