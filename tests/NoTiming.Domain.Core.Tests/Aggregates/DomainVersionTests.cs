using NC.Domain.Exceptions;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;

namespace NoTiming.Domain.Core.Tests.Aggregates;

public sealed class DomainVersionTests
{
    [Fact]
    public void Constructor_WhenStoredVersionMatchesCode_ShouldLoad()
    {
        var phase = CreatePhase(storedDomainVersion: 1);

        Assert.Equal(1, phase.DomainVersion);
    }

    [Fact]
    public void Constructor_WhenStoredVersionIsMissing_ShouldRefuseIt()
    {
        var exception = Assert.Throws<DomainException>(() => CreatePhase(storedDomainVersion: 0));

        Assert.Equal("Phase: stored 0, code 1, delta -1", exception.Message);
    }

    [Fact]
    public void Constructor_WhenStoredVersionIsNewer_ShouldRefuseIt()
    {
        var exception = Assert.Throws<DomainException>(() => CreatePhase(storedDomainVersion: 2));

        Assert.Equal("Phase: stored 2, code 1, delta 1", exception.Message);
    }

    [Fact]
    public void Constructor_WhenNoStoredVersionIsGiven_ShouldBuildNewEntity()
    {
        var phase = CreatePhase(storedDomainVersion: null);

        Assert.Equal(1, phase.DomainVersion);
    }

    [Fact]
    public void Constructor_WhenVersionIsOverridden_ShouldRefuseTheDefaultVersion()
    {
        var exception = Assert.Throws<DomainException>(() => CreateRanking(storedDomainVersion: 1));

        Assert.Equal("Ranking: stored 1, code 2, delta -1", exception.Message);
    }

    static Ranking CreateRanking(int? storedDomainVersion)
    {
        return new Ranking(
            "Ranking",
            true,
            ParticipationCategory.Senior,
            null,
            null,
            null,
            null,
            null,
            [],
            eventId: 1,
            id: 1,
            storedDomainVersion
        );
    }

    static Phase CreatePhase(int? storedDomainVersion)
    {
        return new Phase(
            "GATE1",
            20,
            40,
            40,
            false,
            null,
            null,
            null,
            null,
            null,
            false,
            false,
            false,
            id: 1,
            storedDomainVersion: storedDomainVersion
        );
    }
}
