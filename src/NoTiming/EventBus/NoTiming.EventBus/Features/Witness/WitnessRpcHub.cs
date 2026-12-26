using NoTiming.EventBus.Abstractions;

namespace NoTiming.EventBus.Features.Witness;

/// <summary>
/// Witness (Ui) clients join this hub to receive change notices. They send nothing through it: writes go through the API.
/// </summary>
internal class WitnessRpcHub : NoTimingHubBase
{
    public WitnessRpcHub(ILogger<WitnessRpcHub> logger)
        : base(logger) { }
}
