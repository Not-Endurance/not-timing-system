using System.Globalization;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Helpers;

namespace NoTiming.Domain.Core.Objects.TrackRecords;

/// <summary>An athlete or a horse that has competed.</summary>
public sealed record TrackRecordSubject
{
    /// <summary>
    /// Every athlete or horse in the participations. The names are those of the newest ride. The names used in older rides are
    /// kept as search terms.
    /// </summary>
    public static IReadOnlyList<TrackRecordSubject> ReadAll(
        TrackRecordKind kind,
        IEnumerable<Participation> participations
    )
    {
        return participations
            .OrderByDescending(x => x.Phases.First().StartTime?._stamp)
            .Select(x => ReadFrom(kind, x))
            .GroupBy(x => IdentityOf(x.Id, x.Name))
            .Select(Merge)
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Whether the participation is a ride of the athlete or horse. Some athletes in old events have no id, only 0, so those
    /// are told apart by name.
    /// </summary>
    public static bool IsRideOf(TrackRecordKind kind, int id, string? name, Participation participation)
    {
        var subject = ReadFrom(kind, participation);
        return IdentityOf(subject.Id, subject.Name) == IdentityOf(id, name);
    }

    public TrackRecordSubject(
        TrackRecordKind kind,
        int id,
        string name,
        string? nameEnglish,
        string? feiId,
        Country? country,
        IEnumerable<string> searchTerms
    )
    {
        Kind = kind;
        Id = id;
        Name = name;
        NameEnglish = nameEnglish;
        FeiId = feiId;
        Country = country;
        SearchTerms = searchTerms.ToList();
    }

    public TrackRecordKind Kind { get; }
    public int Id { get; }
    public string Name { get; }
    public string? NameEnglish { get; }
    public string? FeiId { get; }

    /// <summary>The athlete's country. A horse has none.</summary>
    public Country? Country { get; }

    /// <summary>Every name and FEI ID used in any ride.</summary>
    public IReadOnlyList<string> SearchTerms { get; }

    public bool Matches(string term)
    {
        var part = term.Trim();
        return SearchTerms.Any(x => x.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    public string GetDisplayName(CultureInfo? culture = null)
    {
        return NameRenderingHelper.Render(Name, NameEnglish, culture: culture);
    }

    public bool Equals(TrackRecordSubject? other)
    {
        return other != null && Kind == other.Kind && IdentityOf(Id, Name) == IdentityOf(other.Id, other.Name);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, IdentityOf(Id, Name));
    }

    public override string ToString()
    {
        return GetDisplayName();
    }

    static TrackRecordSubject ReadFrom(TrackRecordKind kind, Participation participation)
    {
        var (athlete, horse) = (participation.Combination.Athlete, participation.Combination.Horse);
        return kind switch
        {
            TrackRecordKind.Athlete => Create(
                athlete.Id,
                athlete.Name,
                athlete.NameEnglish,
                athlete.FeiId,
                athlete.Country
            ),
            TrackRecordKind.Horse => Create(horse.Id, horse.Name, horse.NameEnglish, horse.FeiId, null),
            _ => throw GuardHelper.Exception($"Unknown track record kind '{kind}'"),
        };

        TrackRecordSubject Create(int id, string name, string? nameEnglish, string? feiId, Country? country)
        {
            var terms = new[] { name, nameEnglish, feiId }.Where(x => !string.IsNullOrWhiteSpace(x));
            return new(kind, id, name, nameEnglish, feiId, country, terms!);
        }
    }

    static TrackRecordSubject Merge(IEnumerable<TrackRecordSubject> newestFirst)
    {
        var all = newestFirst.ToList();
        var newest = all.First();
        return new(
            newest.Kind,
            newest.Id,
            newest.Name,
            FirstFilled(all.Select(x => x.NameEnglish)),
            FirstFilled(all.Select(x => x.FeiId)),
            newest.Country,
            all.SelectMany(x => x.SearchTerms).Distinct(StringComparer.OrdinalIgnoreCase)
        );
    }

    static string? FirstFilled(IEnumerable<string?> values)
    {
        return values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
    }

    static (int Id, string? Name) IdentityOf(int id, string? name)
    {
        return (id, id == 0 ? Normalize(name) : null);
    }

    // Names match when they differ only in case and spaces, as in the migration that merged the duplicates.
    static string Normalize(string? name)
    {
        var words = (name ?? string.Empty).Normalize().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words).ToLowerInvariant();
    }
}
