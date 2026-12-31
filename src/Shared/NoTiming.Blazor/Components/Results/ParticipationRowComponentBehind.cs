using Microsoft.AspNetCore.Components;
using NC.Blazor.Components.Abstractions;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Blazor.Components.Results;

/// <summary>One participation in a printable list: a header, the summary and the table of its phases.</summary>
public class ParticipationRowComponentBehind : NComponent
{
    protected override bool ObserveBreakpointChanges => true;
    protected bool UseInlineLayout => !IsMdAndDown;

    [Parameter, EditorRequired]
    public Participation Participation { get; set; } = default!;

    /// <summary>What tells this row from the others, on one line. Its items use the <c>results-row-identity-item</c> class.</summary>
    [Parameter, EditorRequired]
    public RenderFragment Header { get; set; } = default!;

    [Parameter]
    public bool ShowTotals { get; set; } = true;

    [Parameter]
    public bool ShowTable { get; set; } = true;

    [Parameter]
    public bool RenderVetData { get; set; }
}
