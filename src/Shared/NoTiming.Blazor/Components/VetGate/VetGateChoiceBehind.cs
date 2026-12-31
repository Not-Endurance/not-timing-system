using Microsoft.AspNetCore.Components;
using MudBlazor;
using NC.Blazor.Components.Abstractions;

namespace NoTiming.Blazor.Components.VetGate;

/// <summary>One finding as a row of large buttons, for use on a phone. Pressing the chosen one again clears it.</summary>
public abstract class VetGateChoiceBehind<T> : NComponent
    where T : struct
{
    [Parameter, EditorRequired]
    public string Label { get; set; } = default!;

    [Parameter, EditorRequired]
    public IReadOnlyList<T> Options { get; set; } = [];

    [Parameter]
    public T? Value { get; set; }

    [Parameter]
    public EventCallback<T?> ValueChanged { get; set; }

    [Parameter]
    public Func<T, string> GetText { get; set; } = x => x.ToString() ?? string.Empty;

    [Parameter]
    public Func<T, Color> GetColor { get; set; } = _ => Color.Primary;

    protected bool IsSelected(T option)
    {
        return Value.HasValue && EqualityComparer<T>.Default.Equals(Value.Value, option);
    }

    protected async Task Toggle(T option)
    {
        try
        {
            await ValueChanged.InvokeAsync(IsSelected(option) ? null : option);
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
    }
}
