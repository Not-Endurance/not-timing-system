using NoTiming.Application.Contracts.Shared.Models;
using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Application.Contracts.TrackRecords;

public class TrackRecordSubjectModel
{
    public static TrackRecordSubjectModel MapFrom(TrackRecordSubject subject)
    {
        return new TrackRecordSubjectModel
        {
            Kind = subject.Kind,
            Id = subject.Id,
            Name = subject.Name,
            NameEnglish = subject.NameEnglish,
            FeiId = subject.FeiId,
            Country = subject.Country == null ? null : CountryModel.From(subject.Country),
            SearchTerms = subject.SearchTerms.ToArray(),
        };
    }

    public TrackRecordKind Kind { get; init; }
    public int Id { get; init; }
    public string Name { get; init; } = default!;
    public string? NameEnglish { get; init; }
    public string? FeiId { get; init; }
    public CountryModel? Country { get; init; }
    public string[] SearchTerms { get; init; } = [];

    public TrackRecordSubject MapToEntity()
    {
        return new TrackRecordSubject(Kind, Id, Name, NameEnglish, FeiId, Country?.MapToEntity(), SearchTerms);
    }
}
