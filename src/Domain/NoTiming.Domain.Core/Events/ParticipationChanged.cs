using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Objects.Payloads;

namespace NoTiming.Domain.Core.Events;

/// <summary>
/// A participation changed, with its current state. IsRemote is false for changes this client made itself. HasCompletedPhase is true when
/// the change completed a phase, and stays false on clients that do not track it.
/// </summary>
public record ParticipationChanged : ParticipationPayload
{
    public ParticipationChanged(Participation participation, bool isRemote, bool hasCompletedPhase = false)
        : base(participation)
    {
        IsRemote = isRemote;
        HasCompletedPhase = hasCompletedPhase;
    }

    public bool IsRemote { get; }
    public bool HasCompletedPhase { get; }
}
