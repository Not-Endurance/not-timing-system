using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Application.Contracts.TrackRecords;

public class TrackRecordModel
{
    public static TrackRecordModel MapFrom(TrackRecord record)
    {
        return new TrackRecordModel
        {
            Subject = TrackRecordSubjectModel.MapFrom(record.Subject),
            Entries = record.Entries.Select(TrackRecordEntryModel.MapFrom).ToArray(),
        };
    }

    public TrackRecordSubjectModel Subject { get; init; } = default!;
    public TrackRecordEntryModel[] Entries { get; init; } = [];

    public TrackRecord MapToEntity()
    {
        return new TrackRecord(Subject.MapToEntity(), Entries.Select(x => x.MapToEntity()));
    }
}
