using NC.Application.Behinds.Adapters;

namespace NoTiming.Application.Contracts.Access;

/// <summary>
/// The answer of <see cref="VetGateAccessPolicy"/> for the current user and the selected event. It only decides what to
/// show.
/// </summary>
public interface IVetGateAccess : IStatefulService
{
    bool CanRecordVetGate { get; }
}
