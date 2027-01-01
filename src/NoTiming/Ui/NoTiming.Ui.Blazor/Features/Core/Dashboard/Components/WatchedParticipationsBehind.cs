using NC.Blazor.Components.Abstractions;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Ui.Blazor.Features.Core.Dashboard.Components;

/// <summary>The participations a person watches: one line with the totals for each, and its phases when it is open.</summary>
public class WatchedParticipationsBehind : NComponent
{
    readonly HashSet<int> _open = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<Participation> Participations { get; set; } = [];

    /// <summary>Called with the id of the participation that the person doesn't want to watch any more.</summary>
    [Parameter]
    public EventCallback<int> OnStopWatchingSafe { get; set; }

    protected bool IsOpen(int participationId)
    {
        return _open.Contains(participationId);
    }

    protected void ToggleOpen(int participationId)
    {
        if (!_open.Remove(participationId))
        {
            _open.Add(participationId);
        }
    }
}
