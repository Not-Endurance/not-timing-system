using NoTiming.Domain.Enums;

namespace NoTiming.Blazor.Components.VetGate;

public static class VetGateTexts
{
    public static string Result(VetGateResult result)
    {
        return result == VetGateResult.Fail ? Fail_string : Pass_string;
    }
}
