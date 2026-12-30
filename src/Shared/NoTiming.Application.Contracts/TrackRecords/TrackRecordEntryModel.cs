using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Application.Contracts.TrackRecords;

public class TrackRecordEntryModel
{
    public static TrackRecordEntryModel MapFrom(TrackRecordEntry entry)
    {
        return new TrackRecordEntryModel
        {
            Event = EventInformationModel.From(entry.Event),
            Participation = ParticipationModel.MapFrom(entry.Participation),
            Placings = entry.Placings.Select(TrackRecordPlacingModel.MapFrom).ToArray(),
        };
    }

    public EventInformationModel Event { get; init; } = default!;
    public ParticipationModel Participation { get; init; } = default!;
    public TrackRecordPlacingModel[] Placings { get; init; } = [];

    public TrackRecordEntry MapToEntity()
    {
        return new TrackRecordEntry(
            Event.MapToEntity(),
            Participation.MapToEntity(),
            Placings.Select(x => x.MapToEntity())
        );
    }
}
