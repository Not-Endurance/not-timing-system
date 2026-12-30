using NoTiming.Judge.Contracts.Features.Setup.ConfigureEvents;

namespace NoTiming.Judge.Blazor.Features.Setup.ConfigureEvents;

public class ConfigureEventContentBehind : SetupFormContent<ConfigureEventFormModel>
{
    /// <summary>The server leaves the operators out for a person who can't operate the event, so an empty list says nothing.</summary>
    protected bool ShowOperators => !ReadOnly || Model.Operators.Count > 0;
}
