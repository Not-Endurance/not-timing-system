using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Objects.Payloads;

namespace NoTiming.Domain.Core.Events;

/// <summary>
/// A participation changed, with its current state. IsRemote is false for changes this client made itself.
/// </summary>
public record ParticipationChanged : ParticipationPayload
{
    public ParticipationChanged(Participation participation, bool isRemote)
        : base(participation)
    {
        IsRemote = isRemote;
    }

    public bool IsRemote { get; }
}
