using System.Linq.Expressions;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.Extensions.Logging.Abstractions;
using NC.Domain.Exceptions;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Features.Participations;
using NoTiming.Api.Application.Features.Snapshots;
using NoTiming.Api.Application.Features.Ui.Authorization;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Tests.Snapshots;

public sealed class SnapshotApplicationServiceTests
{
    const int EVENT_ID = 9;
    const int USER_ID = 4;
    const string REFUSED_MESSAGE = "Only authorized event staff can send snapshots for this event.";

    [Fact]
    public async Task ApplyFromWitness_WhenThePolicyRefusesTheSender_ShouldRefuseBeforeReadingAnyParticipation()
    {
        var policy = new RecordingAccessPolicy(allowed: false);
        var participations = new RecordingParticipations();
        var changes = new RecordingChanges();
        var service = CreateService(policy, participations, changes);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => service.Apply(USER_ID, EVENT_ID, GroupWithEntry(7))
        );

        Assert.Equal(REFUSED_MESSAGE, exception.Message);
        Assert.Equal((USER_ID, EVENT_ID), Assert.Single(policy.Asked));
        Assert.Equal(0, participations.Reads);
        Assert.Equal(0, changes.Updates);
    }

    [Fact]
    public async Task ApplyFromWitness_WhenThePolicyAllowsTheSender_ShouldLookUpTheEntries()
    {
        var policy = new RecordingAccessPolicy(allowed: true);
        var participations = new RecordingParticipations();
        var service = CreateService(policy, participations, new RecordingChanges());

        var applied = await service.Apply(USER_ID, EVENT_ID, GroupWithEntry(7));

        Assert.Equal((USER_ID, EVENT_ID), Assert.Single(policy.Asked));
        Assert.Equal(1, participations.Reads);
        Assert.Empty(applied);
    }

    static SnapshotApplicationService CreateService(
        RecordingAccessPolicy policy,
        RecordingParticipations participations,
        RecordingChanges changes
    )
    {
        return new SnapshotApplicationService(
            policy,
            participations,
            changes,
            new EventWriteLocks(),
            NullLogger<SnapshotApplicationService>.Instance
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

    sealed class RecordingChanges : IParticipationChangeRepository
    {
        public int Updates { get; private set; }

        public Task UpdateAndAnnounceChange(ParticipationModel participation)
        {
            Updates++;
            return Task.CompletedTask;
        }
    }

    sealed class RecordingParticipations : IMongoRepository<ParticipationModel>
    {
        public int Reads { get; private set; }

        public Task<ParticipationModel?> Read(Expression<Func<ParticipationModel, bool>> filter)
        {
            Reads++;
            return Task.FromResult<ParticipationModel?>(null);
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
            throw new NotSupportedException();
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
