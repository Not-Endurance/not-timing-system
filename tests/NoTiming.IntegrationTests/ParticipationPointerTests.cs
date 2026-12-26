using MongoDB.Bson;
using MongoDB.Driver;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;

namespace NoTiming.IntegrationTests;

/// <summary>Rankings and handouts store participation ids, and the API returns them with the current participation.</summary>
public sealed class ParticipationPointerTests : IClassFixture<NoTimingIntegrationFixture>
{
    readonly NoTimingIntegrationFixture _fixture;
    readonly IMongoDatabase _database;

    public ParticipationPointerTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
        _database = new MongoClient(fixture.MongoConnectionString).GetDatabase("nts");
    }

    [Fact]
    public async Task Create_WhenRankingHasParticipation_ShouldStoreOnlyItsId()
    {
        const int eventId = 1901;
        using var api = new NoTimingApiDriver(_fixture);
        var participation = IntegrationPayloadFactory.ActiveParticipation(eventId, 1, 19011);
        await api.Create(participation);

        await api.Create(IntegrationPayloadFactory.Ranking(eventId, [participation], 19012));

        var stored = await ReadStored("event_rankings", 19012);
        var entry = Assert.Single(stored["Entries"].AsBsonArray).AsBsonDocument;
        Assert.Equal(19011, entry["ParticipationId"].AsInt32);
        Assert.False(entry.Contains("Participation"));
    }

    [Fact]
    public async Task Create_WhenHandoutHasParticipation_ShouldStoreOnlyItsId()
    {
        const int eventId = 1902;
        using var api = new NoTimingApiDriver(_fixture);
        var participation = IntegrationPayloadFactory.ActiveParticipation(eventId, 1, 19021);
        await api.Create(participation);

        await api.Create(IntegrationPayloadFactory.Handout(participation, 19022));

        var stored = await ReadStored("event_handouts", 19022);
        Assert.Equal(19021, stored["ParticipationId"].AsInt32);
        Assert.False(stored.Contains("Participation"));
    }

    [Fact]
    public async Task Read_WhenParticipationChanged_ShouldReturnTheCurrentParticipation()
    {
        const int eventId = 1903;
        using var api = new NoTimingApiDriver(_fixture);
        var participation = IntegrationPayloadFactory.ActiveParticipation(eventId, 1, 19031);
        await api.Create(participation);
        await api.Create(IntegrationPayloadFactory.Ranking(eventId, [participation], 19032));
        await api.Create(IntegrationPayloadFactory.Handout(participation, 19033));

        participation.Withdraw();
        await api.Update(participation);

        var ranking = Assert.Single(await api.ReadRankings(eventId));
        Assert.True(Assert.Single(ranking.Entries).Participation.IsEliminated());
        var handout = Assert.Single(await api.ReadHandouts(eventId));
        Assert.True(Assert.Single(handout.Entries).Participation.IsEliminated());
    }

    [Fact]
    public async Task Update_WhenRankingHoldsAnOlderParticipation_ShouldNotChangeTheParticipation()
    {
        const int eventId = 1904;
        using var api = new NoTimingApiDriver(_fixture);
        var participation = IntegrationPayloadFactory.ActiveParticipation(eventId, 1, 19041);
        await api.Create(participation);
        await api.Create(IntegrationPayloadFactory.Ranking(eventId, [participation], 19042));
        var older = Assert.Single(await api.ReadRankings(eventId));
        participation.Withdraw();
        await api.Update(participation);

        await api.Update(older);

        Assert.True((await api.ReadParticipation(eventId, 19041)).IsEliminated());
        var ranking = Assert.Single(await api.ReadRankings(eventId));
        Assert.True(Assert.Single(ranking.Entries).Participation.IsEliminated());
    }

    [Fact]
    public async Task Create_WhenParticipationDoesNotExist_ShouldRefuseTheRanking()
    {
        const int eventId = 1905;
        using var api = new NoTimingApiDriver(_fixture);
        var participation = IntegrationPayloadFactory.ActiveParticipation(eventId, 1, 19051);

        var exception = await Assert.ThrowsAnyAsync<Exception>(
            () => api.Create(IntegrationPayloadFactory.Ranking(eventId, [participation], 19052))
        );

        Assert.Contains("was not found in event", exception.Message);
        Assert.Empty(await api.ReadRankings(eventId));
    }

    Task<BsonDocument> ReadStored(string collection, int id)
    {
        return _database.GetCollection<BsonDocument>(collection).Find(new BsonDocument("_id", id)).SingleAsync();
    }
}
