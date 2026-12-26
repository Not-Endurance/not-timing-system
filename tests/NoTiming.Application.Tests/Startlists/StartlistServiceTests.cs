using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NoTiming.Application.Startlists;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Application.Tests.Startlists;

public sealed class StartlistServiceTests
{
    /// <summary>The fixed time the startlists in these tests are built for.</summary>
    static readonly DateTimeOffset Now = new(2026, 12, 26, 10, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public async Task Handle_WhenParticipationEliminated_ShouldExcludeFromUpcoming()
    {
        var eliminatedParticipation = CreateParticipationWithHistoryAndFutureStart(301, new Withdrawn());
        var service = new StartlistService(ListenerOf(eliminatedParticipation), new FixedTime(Now));

        await service.Handle(new Changed<Participation>(eliminatedParticipation.Id), CancellationToken.None);

        Assert.DoesNotContain(service.Upcoming, x => x.Number == 301);
        Assert.Contains(service.History, x => x.Number == 301);
    }

    [Fact]
    public async Task Handle_WhenParticipationRestored_ShouldReturnParticipationToUpcoming()
    {
        var eliminatedParticipation = CreateParticipationWithHistoryAndFutureStart(301, new Withdrawn());
        var restoredParticipation = CreateParticipationWithHistoryAndFutureStart(301);
        var listener = ListenerOf(eliminatedParticipation);
        var service = new StartlistService(listener, new FixedTime(Now));
        await service.Handle(new Changed<Participation>(eliminatedParticipation.Id), CancellationToken.None);

        await listener.Apply(restoredParticipation);
        await service.Handle(new Changed<Participation>(restoredParticipation.Id), CancellationToken.None);

        Assert.Contains(service.Upcoming, x => x.Number == 301);
    }

    /// <summary>A listener whose cache already holds the given states, as a load at start-up would leave it.</summary>
    static ChangeListener<Participation> ListenerOf(params Participation[] items)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        var listener = new ChangeListener<Participation>(_ => Task.FromResult<Participation?>(null), retry);
        listener.Replace(items);
        return listener;
    }

    static Participation CreateParticipationWithHistoryAndFutureStart(int number, Eliminated? eliminated = null)
    {
        var now = Now;
        var firstStart = now.AddHours(-2);
        var firstArrive = firstStart.AddHours(1);
        var firstPresent = firstArrive.AddMinutes(5);
        var phases = new[]
        {
            CreatePhase(firstStart, firstArrive, firstPresent),
            CreatePhase(now.AddMinutes(30), isFinal: true),
        };
        var country = new Country(number, "Bulgaria", "BG", "BUL", "bg-BG");
        var athlete = new Athlete($"Athlete {number}", null, country, null, null, number);
        var horse = new Horse($"Horse {number}", null, null, number);
        var totalDistance = phases.Sum(x => x.Length);
        var combination = new Combination(number, athlete, horse, null, $"{totalDistance:0.##}", null, number);

        return new Participation(
            ParticipationCategory.Senior,
            new Competition("Competition", false),
            combination,
            new PhaseCollection(phases),
            eliminated,
            eventId: 1,
            id: number
        );
    }

    static Phase CreatePhase(
        DateTimeOffset? start = null,
        DateTimeOffset? arrive = null,
        DateTimeOffset? present = null,
        bool isFinal = false
    )
    {
        return new Phase(
            "",
            20,
            40,
            isFinal ? null : 40,
            isFinal,
            null,
            Timestamp.Create(start),
            Timestamp.Create(arrive),
            Timestamp.Create(present),
            null,
            false,
            false,
            false
        );
    }

    sealed class FixedTime : TimeProvider
    {
        // GetLocalNow converts from UTC, so the fake must return a UTC instant.
        readonly DateTimeOffset _now;

        public FixedTime(DateTimeOffset now)
        {
            _now = now.ToUniversalTime();
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}
