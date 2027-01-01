using System.Linq.Expressions;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.Extensions.Logging.Abstractions;
using NC.Domain.Exceptions;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Features.Participations;
using NoTiming.Api.Application.Features.Snapshots;
using NoTiming.Api.Application.Features.Ui.Authorization;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Application.Tests.Snapshots;

public sealed class SnapshotApiServiceTests
{
    const int EVENT_ID = 9;
    const int USER_ID = 4;
    const string REFUSED_MESSAGE = "Only authorized event staff can send snapshots for this event.";

    [Fact]
    public async Task ApplyFromWitness_WhenThePolicyRefusesTheSender_ShouldRefuseBeforeReadingAnyParticipation()
    {
        var policy = new RecordingAccessPolicy(allowed: false);
        var participations = new RecordingParticipations();
        var service = CreateService(policy, participations);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => service.Apply(USER_ID, EVENT_ID, GroupWithEntry(7))
        );

        Assert.Equal(REFUSED_MESSAGE, exception.Message);
        Assert.Equal((USER_ID, EVENT_ID), Assert.Single(policy.Asked));
        Assert.Equal(0, participations.Reads);
        Assert.Equal(0, participations.Updates);
    }

    [Fact]
    public async Task ApplyFromWitness_WhenThePolicyAllowsTheSender_ShouldLookUpTheEntries()
    {
        var policy = new RecordingAccessPolicy(allowed: true);
        var participations = new RecordingParticipations();
        var service = CreateService(policy, participations);

        await service.Apply(USER_ID, EVENT_ID, GroupWithEntry(7));

        Assert.Equal((USER_ID, EVENT_ID), Assert.Single(policy.Asked));
        Assert.Equal(1, participations.Reads);
    }

    [Fact]
    public async Task Apply_WhenATimeIsRefused_ShouldStillRecordTheOnesAroundIt()
    {
        var participations = new RecordingParticipations(Started(1), Started(2), Started(3));

        var outcome = await Send(
            participations,
            SnapshotType.Arrive,
            (1, "10:00:01"),
            (2, "08:00:00"),
            (3, "10:00:03")
        );

        Assert.Equal(
            [(1, SnapshotEntryStatus.Recorded), (2, SnapshotEntryStatus.Refused), (3, SnapshotEntryStatus.Recorded)],
            outcome.Entries.Select(x => (x.Number, x.Status))
        );
        Assert.Equal([1, 3], outcome.Applied.Select(x => x.Combination.Number));
        Assert.Equal(2, participations.Updates);
    }

    [Fact]
    public async Task Apply_WhenTheSameGroupIsSentTwice_ShouldAnswerThatItIsAlreadyRecorded()
    {
        var participations = new RecordingParticipations(Started(1), Started(2));
        await Send(participations, SnapshotType.Arrive, (1, "10:00:01"), (2, "10:00:02"));

        var outcome = await Send(participations, SnapshotType.Arrive, (1, "10:00:01"), (2, "10:00:02"));

        Assert.All(outcome.Entries, x => Assert.Equal(SnapshotEntryStatus.AlreadyRecorded, x.Status));
        Assert.Empty(outcome.Applied);
        Assert.Equal(2, participations.Updates);
    }

    [Fact]
    public async Task Apply_WhenThePresentationIsNotAfterTheArrival_ShouldRefuseItWithTheRule()
    {
        var participations = new RecordingParticipations(Started(1, arrive: "10:00:01"));

        var outcome = await Send(participations, SnapshotType.Present, (1, "10:00:01"));

        AssertRefused(outcome, "__cannot_be_sooner_than__string");
    }

    [Fact]
    public async Task Apply_WhenADifferentArrivalIsStored_ShouldRefuseIt()
    {
        var participations = new RecordingParticipations(Started(1, arrive: "10:00:01"));

        var outcome = await Send(participations, SnapshotType.Arrive, (1, "10:00:09"));

        AssertRefused(outcome, "__is_already_recorded_at__string");
    }

    [Fact]
    public async Task Apply_WhenTheParticipationIsComplete_ShouldRefuseIt()
    {
        var participations = new RecordingParticipations(Started(1, arrive: "10:00:01", present: "10:10:00"));

        var outcome = await Send(participations, SnapshotType.Arrive, (1, "12:00:00"));

        AssertRefused(outcome, "The_participation_is_already_complete_string");
    }

    [Fact]
    public async Task Apply_WhenNoParticipationHasTheNumber_ShouldRefuseIt()
    {
        var outcome = await Send(new RecordingParticipations(), SnapshotType.Arrive, (99, "10:00:01"));

        AssertRefused(outcome, "No_participation_has_this_number_string");
    }

    // Without a localizer a text is its own key, which is enough to tell the reasons apart.
    static void AssertRefused(SnapshotOutcomeModel outcome, string reason)
    {
        var entry = Assert.Single(outcome.Entries);
        Assert.Equal(SnapshotEntryStatus.Refused, entry.Status);
        Assert.Equal(reason, entry.Reason);
        Assert.Empty(outcome.Applied);
    }

    static Task<SnapshotOutcomeModel> Send(
        RecordingParticipations participations,
        SnapshotType type,
        params (int Number, string Time)[] times
    )
    {
        var entries = times.Select(x => new SnapshotModel
        {
            Number = x.Number,
            Name = "Rider",
            Timestamp = x.Time,
        });
        var group = new SnapshotGroupModel { Type = type, Entries = entries.ToArray() };
        return CreateService(new RecordingAccessPolicy(allowed: true), participations).Apply(USER_ID, EVENT_ID, group);
    }

    /// <summary>A participation with one phase that started at 09:00:00.</summary>
    static ParticipationModel Started(int number, string? arrive = null, string? present = null)
    {
        var athlete = new Athlete("Rider", null, new Country(1, "Bulgaria", "BG", "BUL", "bg-BG"), null, null, number);
        var combination = new Combination(
            number,
            athlete,
            new Horse("Horse", null, null, number),
            club: null,
            distance: "40",
            restrictions: SpeedRestrictions.None,
            id: number
        );
        var phase = new Phase(
            gate: "GATE1/40",
            length: 40,
            maxRecovery: 40,
            rest: null,
            isFinal: true,
            compulsoryThresholdSpan: null,
            startTime: new Timestamp("09:00:00"),
            arriveTime: arrive == null ? null : new Timestamp(arrive),
            presentTime: present == null ? null : new Timestamp(present),
            representTime: null,
            isRepresentationRequested: false,
            isRequiredInspectionRequested: false,
            isRequiredInspectionCompulsory: false,
            id: number
        );
        return ParticipationModel.MapFrom(
            new Participation(
                ParticipationCategory.Senior,
                new Competition("CEI 1*", true),
                combination,
                new PhaseCollection([phase]),
                notQualified: null,
                EVENT_ID,
                id: number
            )
        );
    }

    static SnapshotApiService CreateService(RecordingAccessPolicy policy, RecordingParticipations participations)
    {
        return new SnapshotApiService(
            policy,
            participations,
            new EventWriteLocks(),
            NullLogger<SnapshotApiService>.Instance
        );
    }

    static SnapshotGroupModel GroupWithEntry(int number)
    {
        return new SnapshotGroupModel
        {
            Type = SnapshotType.Arrive,
            Entries =
            [
                new SnapshotModel
                {
                    Number = number,
                    Name = $"Participant #{number}",
                    Timestamp = "2026-12-26T10:00:00",
                },
            ],
        };
    }

    sealed class RecordingAccessPolicy : IReceiveSnapshotAccessPolicy
    {
        readonly bool _allowed;

        public RecordingAccessPolicy(bool allowed)
        {
            _allowed = allowed;
        }

        public List<(int UserId, int EventId)> Asked { get; } = [];

        public Task<bool> CanReceiveSnapshots(int userId, int eventId)
        {
            Asked.Add((userId, eventId));
            return Task.FromResult(_allowed);
        }
    }

    sealed class RecordingParticipations : IMongoRepository<ParticipationModel>
    {
        readonly List<ParticipationModel> _stored;

        public RecordingParticipations(params ParticipationModel[] stored)
        {
            _stored = [.. stored];
        }

        public int Reads { get; private set; }

        public int Updates { get; private set; }

        public Task<ParticipationModel?> Read(Expression<Func<ParticipationModel, bool>> filter)
        {
            Reads++;
            return Task.FromResult(_stored.FirstOrDefault(filter.Compile()));
        }

        public Task<ParticipationModel?> Read(int id)
        {
            throw new NotSupportedException();
        }

        public Task Create(ParticipationModel item)
        {
            throw new NotSupportedException();
        }

        public Task Update(ParticipationModel item)
        {
            Updates++;
            _stored[_stored.FindIndex(x => x.Id == item.Id)] = item;
            return Task.CompletedTask;
        }

        public Task Delete(ParticipationModel item)
        {
            throw new NotSupportedException();
        }

        public Task Delete(int id)
        {
            throw new NotSupportedException();
        }

        public Task DeleteMany(IEnumerable<ParticipationModel> items)
        {
            throw new NotSupportedException();
        }

        public Task DeleteMany(Expression<Func<ParticipationModel, bool>> filter)
        {
            throw new NotSupportedException();
        }

        public Task<IEnumerable<ParticipationModel>> ReadMany()
        {
            throw new NotSupportedException();
        }

        public Task<IEnumerable<ParticipationModel>> ReadMany(Expression<Func<ParticipationModel, bool>> filter)
        {
            throw new NotSupportedException();
        }

        public Task<IEnumerable<ParticipationModel>> ReadMany(ODataQueryOptions<ParticipationModel> options)
        {
            throw new NotSupportedException();
        }
    }
}
