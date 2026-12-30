using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Ui.Contracts.Features.TrackRecords;

/// <summary>What athletes and horses did in past events. Only for signed-in people.</summary>
public interface ITrackRecordService
{
    /// <summary>Every athlete or horse that has a track record.</summary>
    Task<IReadOnlyList<TrackRecordSubject>> ReadSubjects(TrackRecordKind kind);

    Task<TrackRecord> Read(TrackRecordSubject subject);
}
