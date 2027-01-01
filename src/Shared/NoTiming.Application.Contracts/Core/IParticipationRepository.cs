using NC.Application.CRUD.Ports;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Watcher;

namespace NoTiming.Application.Contracts.Core;

/// <summary>
/// The participations of the selected event: the scoped reads and writes of <see cref="IRepository{T}"/>, the commands a
/// judge sends to change a running participation, and the snapshots a witness sends. Each command runs its rule in the API
/// and returns the participation's new state. A command the API refuses throws a DomainException with the API's reason; a
/// request that fails throws a RepositoryException.
/// </summary>
public interface IParticipationRepository : IRepository<Participation>
{
    /// <summary>
    /// Applies a witness's snapshots in the selected event, and returns an answer for each of them. A snapshot the API
    /// refuses is not applied, and the ones after it still are. Sending a group again is safe.
    /// </summary>
    Task<SnapshotOutcome> ApplySnapshots(SnapshotGroup group);

    Task<Participation?> UpdatePhase(PhaseUpdateModel model);

    Task<Participation?> SetRepresentation(int participationId, bool isRequested);

    Task<Participation?> SetInspection(int participationId, bool isRequested);

    /// <summary>
    /// Records the findings at one phase that differ from <paramref name="original"/>, the exam as the person opened it. The
    /// others keep what is stored, so nobody erases what another person saved meanwhile.
    /// </summary>
    Task<Participation?> RecordVetGate(int participationId, int phaseId, VetGateExam exam, VetGateExam? original);

    Task<Participation?> Withdraw(int participationId);

    Task<Participation?> Retire(int participationId);

    Task<Participation?> FinishNotRanked(int participationId, string reason);

    Task<Participation?> Disqualify(int participationId, DisqualifyCode[] codes, string? reason);

    Task<Participation?> FailToQualify(int participationId, FailToQualifyCode[] codes, string? reason);

    Task<Participation?> RestoreQualification(int participationId);
}
