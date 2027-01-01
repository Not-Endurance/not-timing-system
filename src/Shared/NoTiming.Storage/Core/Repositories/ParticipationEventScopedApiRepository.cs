using NC.Application.HTTP;
using NC.Application.RealtimeChange;
using NC.Exceptions;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Commands;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Storage.REST;

namespace NoTiming.Storage.Core.Repositories;

/// <summary>
/// The participations of the selected event over the REST endpoint, with the commands that change a running
/// participation. The API runs each command's rule and returns the new state, so the commands are sent by the same
/// client as the scoped requests.
/// </summary>
public class ParticipationEventScopedApiRepository
    : EventScopedApiRepository<Participation, ParticipationModel>,
        IParticipationRepository
{
    readonly INoTimingSocketContext _socketContext;

    public ParticipationEventScopedApiRepository(
        ApiClient client,
        EventScopeFactory<Participation> eventScopeFactory,
        INoTimingSocketContext socketContext,
        ChangeListener<Participation>? changes = null
    )
        : base("participations", client, eventScopeFactory, changes)
    {
        _socketContext = socketContext;
    }

    public Task<Participation?> UpdatePhase(PhaseUpdateModel model)
    {
        return Send(x => $"participations/{x}/phase", model);
    }

    public Task<Participation?> SetRepresentation(int participationId, bool isRequested)
    {
        return Send(
            x => $"participations/{x}/{participationId}/representation",
            new ToggleModel { IsRequested = isRequested }
        );
    }

    public Task<Participation?> SetInspection(int participationId, bool isRequested)
    {
        return Send(
            x => $"participations/{x}/{participationId}/inspection",
            new ToggleModel { IsRequested = isRequested }
        );
    }

    public Task<Participation?> RecordVetGate(int participationId, int phaseId, VetGateExam exam, VetGateExam? original)
    {
        return Send(
            x => $"participations/{x}/{participationId}/vet-gate",
            new RecordVetGateModel
            {
                PhaseId = phaseId,
                Exam = VetGateExamModel.MapFrom(exam),
                Original = original == null ? null : VetGateExamModel.MapFrom(original),
            }
        );
    }

    public Task<Participation?> Withdraw(int participationId)
    {
        return Send(x => $"participations/{x}/{participationId}/withdraw", null);
    }

    public Task<Participation?> Retire(int participationId)
    {
        return Send(x => $"participations/{x}/{participationId}/retire", null);
    }

    public Task<Participation?> FinishNotRanked(int participationId, string reason)
    {
        return Send(
            x => $"participations/{x}/{participationId}/finish-not-ranked",
            new FinishNotRankedModel { Reason = reason }
        );
    }

    public Task<Participation?> Disqualify(int participationId, DisqualifyCode[] codes, string? reason)
    {
        return Send(
            x => $"participations/{x}/{participationId}/disqualify",
            new DisqualifyModel { Codes = codes, Reason = reason }
        );
    }

    public Task<Participation?> FailToQualify(int participationId, FailToQualifyCode[] codes, string? reason)
    {
        return Send(
            x => $"participations/{x}/{participationId}/fail-to-qualify",
            new FailToQualifyModel { Codes = codes, Reason = reason }
        );
    }

    public Task<Participation?> RestoreQualification(int participationId)
    {
        return Send(x => $"participations/{x}/{participationId}/restore", null);
    }

    public Task<SnapshotOutcome> ApplySnapshots(SnapshotGroup group)
    {
        var model = SnapshotGroupModel.MapFrom(group);
        return TrackWrite(
            async () =>
            {
                var outcome = await HandleRequest<SnapshotOutcomeModel>(Client.Post($"snapshots/{EventId()}", model));
                GuardHelper.ThrowIfDefault(outcome);
                return new SnapshotOutcome(outcome.Applied.Select(x => MapEntity(x)!).ToList(), outcome.Entries);
            },
            outcome => outcome.Applied
        );
    }

    Task<Participation?> Send(Func<int, string> endpoint, object? payload)
    {
        return SendCore(endpoint(EventId()), payload);
    }

    async Task<Participation?> SendCore(string endpoint, object? payload)
    {
        // A refused command throws a DomainException with the API's rule, and a failed request throws a RepositoryException.
        // The participation the API returns is applied to the cache, as every write through this repository is.
        return await TrackWrite(
            async () =>
                MapEntity(await HandleRequest<ParticipationModel>(Client.Post(endpoint, payload ?? new object()))),
            participation => participation is null ? [] : [participation]
        );
    }

    int EventId()
    {
        var eventId = _socketContext.Event?.Id;
        GuardHelper.ThrowIfDefault(eventId, "Cannot send a participation command before selecting an event.");
        return eventId.Value;
    }
}
