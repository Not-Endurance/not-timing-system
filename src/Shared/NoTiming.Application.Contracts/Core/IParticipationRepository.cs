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
    /// Applies a witness's snapshots in the selected event and returns the participations the API applied. A snapshot the
    /// API refuses is not applied, and it stops the snapshots after it.
    /// </summary>
    Task<IReadOnlyList<Participation>> ApplySnapshots(SnapshotGroup group);

    Task<Participation?> UpdatePhase(PhaseUpdateModel model);

    Task<Participation?> SetRepresentation(int participationId, bool isRequested);

    Task<Participation?> SetInspection(int participationId, bool isRequested);

    /// <summary>Sets or replaces the vet's findings at one phase. An exam without findings removes them.</summary>
    Task<Participation?> RecordVetGate(int participationId, int phaseId, VetGateExam exam);

    Task<Participation?> Withdraw(int participationId);

    Task<Participation?> Retire(int participationId);

    Task<Participation?> FinishNotRanked(int participationId, string reason);

    Task<Participation?> Disqualify(int participationId, DisqualifyCode[] codes, string? reason);

    Task<Participation?> FailToQualify(int participationId, FailToQualifyCode[] codes, string? reason);

    Task<Participation?> RestoreQualification(int participationId);
}
