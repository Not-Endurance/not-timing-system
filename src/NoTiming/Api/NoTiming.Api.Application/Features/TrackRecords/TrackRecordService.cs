using System.Linq.Expressions;
using NC.Application.CRUD.Ports;
using NC.Exceptions;
using NoTiming.Api.Application.Event;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Api.Application.Features.TrackRecords;

/// <summary>The rides of athletes and horses in past events, read from the rankings.</summary>
public sealed class TrackRecordService
{
    readonly IEventInformationBusinessService _events;
    readonly IRepository<ParticipationModel> _participations;
    readonly IRepository<RankingModel> _rankings;

    public TrackRecordService(
        IEventInformationBusinessService events,
        IRepository<ParticipationModel> participations,
        IRepository<RankingModel> rankings
    )
    {
        _events = events;
        _participations = participations;
        _rankings = rankings;
    }

    /// <summary>Every athlete or horse with a ride in the ranking of a past event.</summary>
    public async Task<IReadOnlyList<TrackRecordSubject>> ReadSubjects(TrackRecordKind kind)
    {
        var eventIds = (await _events.ReadPast()).Select(x => x.Id).ToList();
        var rankings = await _rankings.ReadMany(x => eventIds.Contains(x.EventId));
        var rides = rankings.SelectMany(x => x.Entries).Select(x => x.Participation).DistinctBy(x => x.Id);
        return TrackRecordSubject.ReadAll(kind, rides.Select(x => x.MapToEntity()));
    }

    /// <param name="name">Needed only when the id is 0. See <see cref="TrackRecordSubject.IsRideOf"/>.</param>
    /// <returns>Null when there is no ride.</returns>
    public async Task<TrackRecord?> Read(TrackRecordKind kind, int id, string? name)
    {
        var rides = await _participations.ReadMany(RidesOf(kind, id));
        var eventIds = rides.Select(x => x.EventId).Distinct().ToList();
        var events = (await _events.ReadPast()).Where(x => eventIds.Contains(x.Id));
        // The whole ranking is read, because a place that isn't stored yet depends on the other rides.
        var rankings = await _rankings.ReadMany(x => eventIds.Contains(x.EventId));
        return TrackRecord.Create(
            kind,
            id,
            name,
            events.Select(x => x.MapToEntity()),
            rankings.Select(x => x.MapToEntity())
        );
    }

    static Expression<Func<ParticipationModel, bool>> RidesOf(TrackRecordKind kind, int id)
    {
        return kind switch
        {
            TrackRecordKind.Athlete => x => x.Combination.Athlete.Id == id,
            TrackRecordKind.Horse => x => x.Combination.Horse.Id == id,
            _ => throw GuardHelper.Exception($"Unknown track record kind '{kind}'"),
        };
    }
}
