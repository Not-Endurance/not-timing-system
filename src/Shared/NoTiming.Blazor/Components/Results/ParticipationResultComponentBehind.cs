using Microsoft.AspNetCore.Components;
using NC.Blazor.Components.Abstractions;
using NoTiming.Domain.Core.Aggregates.Results;

namespace NoTiming.Blazor.Components.Results;

public class ParticipationResultComponentBehind : NComponent
{
    protected bool HasRank => Entry.Rank != null;
    protected bool ShowTotals => Entry.Rank != null;

    [Parameter, EditorRequired]
    public ParticipationResult Entry { get; set; } = default!;

    [Parameter]
    public bool RenderVetData { get; set; }

    protected string GetRankText()
    {
        if (Entry.Participation.IsEliminated())
        {
            return " ";
        }
        return Entry.Rank?.ToString() ?? string.Empty;
    }
}
