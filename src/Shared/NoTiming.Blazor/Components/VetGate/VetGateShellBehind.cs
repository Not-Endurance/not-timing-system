using MudBlazor;
using NC.Krud.Blazor.Components.Abstractions;
using NoTiming.Application.Contracts.Core;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;

namespace NoTiming.Blazor.Components.VetGate;

public abstract class VetGateShellBehind : KrudShell<VetGateFormModel>
{
    protected IReadOnlyList<VetGateScore> ScoresToC { get; } = [VetGateScore.A, VetGateScore.B, VetGateScore.C];
    protected IReadOnlyList<VetGateScore> ScoresToD { get; } = Enum.GetValues<VetGateScore>();
    protected IReadOnlyList<VetGateResult> Results { get; } = Enum.GetValues<VetGateResult>();
    protected IReadOnlyList<int> Seconds { get; } =
        Enumerable.Range(VetGateExam.MIN_SECONDS, VetGateExam.MAX_SECONDS).ToList();

    /// <summary>What the phase already knows, so the vet isn't asked for it.</summary>
    protected IReadOnlyList<(string Label, string Value)> Times => Model.Phase == null ? [] : ReadTimes(Model.Phase);

    protected static Color GetResultColor(VetGateResult result)
    {
        return result == VetGateResult.Fail ? Color.Error : Color.Success;
    }

    static List<(string Label, string Value)> ReadTimes(Phase phase)
    {
        var times = new List<(string, string)>
        {
            (Gate_string, phase.Gate),
            (Arrive_string, Format(phase.ArriveTime)),
            (Presentation_string, Format(phase.PresentTime)),
        };
        if (phase.IsReinspectionRequested)
        {
            times.Add((Represent_string, phase.RepresentTime?.ToString() ?? Requested_string));
        }

        times.Add((Recovery_string, Format(phase.GetRecoveryInterval())));
        if (phase.IsRequiredInspectionRequested)
        {
            times.Add((RI_Time_string, phase.GetRequiredInspectionTime()?.ToString() ?? Requested_string));
        }

        if (phase.IsRequiredInspectionCompulsory)
        {
            times.Add((CRI_Time_string, phase.GetRequiredInspectionTime()?.ToString() ?? Requested_string));
        }

        return times;
    }

    static string Format(object? value)
    {
        return value?.ToString() ?? "-";
    }
}
