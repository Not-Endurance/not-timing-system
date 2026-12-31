using System.Globalization;
using NoTiming.Domain.Helpers;
using NoTiming.Domain.Objects;

namespace NoTiming.Domain.Core.Aggregates.Participations.Entities;

public class Combination : Entity, INoTimingDisplayable
{
    public static string FormatDistance(decimal distance)
    {
        return distance.ToString("#.##");
    }

    decimal _distance;

    public Combination(
        int number,
        Athlete athlete,
        Horse horse,
        Club? club,
        string distance,
        SpeedRestrictions? restrictions,
        int id,
        int? storedDomainVersion = null
    )
        : base(id, storedDomainVersion: storedDomainVersion)
    {
        Number = number;
        Athlete = athlete;
        Horse = horse;
        Club = club;
        Distance = distance;
        Restrictions = restrictions ?? SpeedRestrictions.None;
    }

    public int Number { get; }
    public Athlete Athlete { get; }
    public Horse Horse { get; }
    public Club? Club { get; }
    public SpeedRestrictions Restrictions { get; }
    public string Distance
    {
        get => FormatDistance(_distance);
        init
        {
            decimal.TryParse(value, NumberFormatInfo.InvariantInfo, out var parsedValue);
            _distance = parsedValue;
        }
    }

    public string GetDisplayName(bool englishNames = false, CultureInfo? culture = null)
    {
        var speed = ToStringHelper.FormatSpeedRestrictions(
            (Speed?)Restrictions.PhaseAverageSpeedMin,
            (Speed?)Restrictions.PhaseAverageSpeedMax
        );
        return $"{hash_string}{Number}: {Athlete.GetDisplayName(englishNames, culture)}, {Horse.GetDisplayName(englishNames, culture)} {speed}";
    }

    /// <summary>
    /// Whether the number starts with the term, or the athlete's or the horse's name contains it, in either spelling.
    /// </summary>
    public bool HasNumberOrName(string term)
    {
        var text = term.Trim();
        return Number.ToString(CultureInfo.InvariantCulture).StartsWith(text.TrimStart('#'), StringComparison.Ordinal)
            || new[] { Athlete.Name, Athlete.NameEnglish, Horse.Name, Horse.NameEnglish }.Any(x =>
                x?.Contains(text, StringComparison.OrdinalIgnoreCase) == true
            );
    }

    public override string ToString()
    {
        return GetDisplayName();
    }
}
