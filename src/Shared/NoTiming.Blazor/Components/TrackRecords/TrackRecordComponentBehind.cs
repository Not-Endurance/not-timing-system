using Microsoft.AspNetCore.Components;
using NC.Blazor.Components.Abstractions;
using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Blazor.Components.TrackRecords;

/// <summary>The rides of one athlete or horse, both on the page and in its printout.</summary>
public class TrackRecordComponentBehind : NComponent
{
    /// <summary>A printout has nothing to click.</summary>
    protected bool IsInteractive => OnToggleSafe.HasDelegate;

    protected string SubjectDetails =>
        string.Join(
            ", ",
            new[]
            {
                string.IsNullOrWhiteSpace(Record.Subject.FeiId) ? null : $"{FEI_ID_string}: {Record.Subject.FeiId}",
                Record.Subject.Country?.ToString(),
            }.Where(x => x != null)
        );

    [Parameter, EditorRequired]
    public TrackRecord Record { get; set; } = default!;

    /// <summary>The ids of the participations shown with their phases.</summary>
    [Parameter, EditorRequired]
    public IReadOnlySet<int> OpenRides { get; set; } = default!;

    /// <summary>Called with the id of the participation whose date and event were clicked.</summary>
    [Parameter]
    public EventCallback<int> OnToggleSafe { get; set; }

    protected static string FormatRide(TrackRecordEntry entry)
    {
        return $"{entry.Date:d} {entry.Event.Name}";
    }

    /// <summary>A ride that counts in several rankings says which category each place is in.</summary>
    protected static string FormatPlacings(TrackRecordEntry entry)
    {
        return entry.Placings.Count == 1
            ? entry.Placings[0].Rank.ToString()
            : string.Join(", ", entry.Placings.Select(x => $"{x.Rank} ({x.Category})"));
    }
}
