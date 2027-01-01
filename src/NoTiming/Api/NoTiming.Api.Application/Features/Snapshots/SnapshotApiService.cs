using NC.Domain.Exceptions;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Features.Participations;
using NoTiming.Api.Application.Features.Ui.Authorization;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using static NoTiming.Shared.Localization.NoTimingStrings;

namespace NoTiming.Api.Application.Features.Snapshots;

/// <summary>Applies snapshots to participations. Each applied snapshot is announced to clients.</summary>
public sealed class SnapshotApiService
{
    readonly ILogger<SnapshotApiService> _logger;
    readonly EventWriteLocks _locks;
    readonly IMongoRepository<ParticipationModel> _participations;
    readonly IReceiveSnapshotAccessPolicy _receiveAccessPolicy;

    public SnapshotApiService(
        IReceiveSnapshotAccessPolicy receiveAccessPolicy,
        IMongoRepository<ParticipationModel> participations,
        EventWriteLocks locks,
        ILogger<SnapshotApiService> logger
    )
    {
        _receiveAccessPolicy = receiveAccessPolicy;
        _participations = participations;
        _logger = logger;
        _locks = locks;
    }

    /// <summary>A witness's snapshots. Only authorized event staff may send them. Every time gets an answer.</summary>
    public async Task<SnapshotOutcomeModel> Apply(int userId, int eventId, SnapshotGroupModel group)
    {
        if (!await _receiveAccessPolicy.CanReceiveSnapshots(userId, eventId))
        {
            throw new DomainException("Only authorized event staff can send snapshots for this event.");
        }

        return await _locks.Run(eventId, () => Apply(eventId, group));
    }

    async Task<SnapshotOutcomeModel> Apply(int eventId, SnapshotGroupModel group)
    {
        var applied = new List<ParticipationModel>();
        var outcomes = new List<SnapshotEntryOutcome>();
        foreach (var entry in group.Entries.Where(x => x.Timestamp != null))
        {
            var outcome = await ApplyEntry(eventId, group.Type, entry, applied);
            outcomes.Add(outcome);
            if (outcome.IsRefused)
            {
                _logger.LogWarning(
                    "Snapshot for #{Number} in event {EventId} was refused: {Reason}",
                    entry.Number,
                    eventId,
                    outcome.Reason
                );
            }
        }

        return new SnapshotOutcomeModel { Applied = [.. applied], Entries = [.. outcomes] };
    }

    async Task<SnapshotEntryOutcome> ApplyEntry(
        int eventId,
        SnapshotType type,
        SnapshotModel entry,
        List<ParticipationModel> applied
    )
    {
        var document = await _participations.Read(x => x.EventId == eventId && x.Combination.Number == entry.Number);
        if (document == null)
        {
            return Refuse(entry, No_participation_has_this_number_string);
        }

        var participation = document.MapToEntity();
        var snapshot = new Snapshot(entry.Number, type, SnapshotMethod.Manual, new Timestamp(entry.Timestamp!));
        if (participation.HasRecorded(snapshot))
        {
            return new SnapshotEntryOutcome(entry.Number, SnapshotEntryStatus.AlreadyRecorded);
        }

        SnapshotResultType result;
        try
        {
            result = participation.Process(snapshot).Type;
        }
        catch (DomainException exception)
        {
            return Refuse(entry, exception.Message);
        }

        if (result != SnapshotResultType.Applied)
        {
            return Refuse(entry, Explain(result, participation.Phases.Current));
        }

        var model = ParticipationModel.MapFrom(participation);
        await _participations.Update(model);
        applied.Add(model);
        return new SnapshotEntryOutcome(entry.Number, SnapshotEntryStatus.Recorded);
    }

    static SnapshotEntryOutcome Refuse(SnapshotModel entry, string reason)
    {
        return new SnapshotEntryOutcome(entry.Number, SnapshotEntryStatus.Refused, reason);
    }

    static string Explain(SnapshotResultType result, Phase phase)
    {
        return result switch
        {
            SnapshotResultType.NotAppliedDueToDuplicateArrive => string.Format(
                __is_already_recorded_at__string,
                Arrival_string,
                phase.ArriveTime
            ),
            SnapshotResultType.NotAppliedDueToDuplicateInspect => string.Format(
                __is_already_recorded_at__string,
                Representation_string,
                phase.RepresentTime
            ),
            SnapshotResultType.NotAppliedDueToParticipationComplete => The_participation_is_already_complete_string,
            SnapshotResultType.NotAppliedDueToSeparateStageLine
            or SnapshotResultType.NotAppliedDueToSeparateFinishLine => This_time_belongs_to_another_finish_line_string,
            _ => result.ToString(),
        };
    }
}
