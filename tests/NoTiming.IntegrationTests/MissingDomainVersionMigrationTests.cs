using MongoDB.Bson;
using MongoDB.Driver;
using NC.Storage.Mongo;
using NoTiming.Application.Contracts.Setup.Models;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Setup.Aggregates;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using Testcontainers.MongoDb;
using ParticipationModel = NoTiming.Application.Contracts.Core.Models.ParticipationModel;
using Setup = NoTiming.Domain.Setup.Aggregates.ConfigureEvents;

namespace NoTiming.IntegrationTests;

/// <summary>
/// Runs the migrations on documents as the app wrote them before DomainVersion existed: null and default values are left out.
/// </summary>
public sealed class MissingDomainVersionMigrationTests : IAsyncLifetime
{
    const int EVENT_ID = 1960;

    readonly RepositoryPaths _paths = RepositoryPaths.Discover();
    readonly MongoDbContainer _mongo = new MongoDbBuilder().WithImage("mongo:6.0").Build();
    IMongoDatabase _database = default!;

    public async Task InitializeAsync()
    {
        MongoConventions.Register();
        await _mongo.StartAsync();
        _database = new MongoClient(_mongo.GetConnectionString()).GetDatabase("nts");
    }

    public async Task DisposeAsync()
    {
        await _mongo.DisposeAsync();
    }

    [Fact]
    public async Task Up_WhenRankingEntryHasNoPlacing_ShouldStampItsVersion()
    {
        await SeedUnplacedRanking();

        await Migrate();

        var ranking = await Read("event_rankings", 11);
        var entry = ranking["Entries"][0].AsBsonDocument;
        Assert.Equal(2, ranking["DomainVersion"].AsInt32);
        Assert.Equal(2, entry["DomainVersion"].AsInt32);
        Assert.Equal(1, entry["ParticipationId"].AsInt32);
    }

    [Fact]
    public async Task Up_WhenParticipationIsRestoredFromAnUnplacedEntry_ShouldLoad()
    {
        await SeedUnplacedRanking();

        await Migrate();

        var stored = await _database
            .GetCollection<ParticipationModel>("event_participations")
            .Find(x => x.Id == 1)
            .SingleAsync();
        Assert.Equal(1, stored.MapToEntity().Id);
    }

    [Fact]
    public async Task Up_WhenConfiguredEventLeavesOutDefaults_ShouldLoad()
    {
        await Insert("configure_events", WithoutVersions(ConfigureEventDocument()));

        await Migrate();

        var stored = await _database
            .GetCollection<ConfigureEventModel>("configure_events")
            .Find(x => x.Id == EVENT_ID)
            .SingleAsync();
        var competition = Assert.Single(stored.MapToEntity().Competitions);
        Assert.Single(competition.Participations);
        Assert.Single(competition.Phases);
    }

    Task Migrate()
    {
        return MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString());
    }

    Task SeedUnplacedRanking()
    {
        var participation = IntegrationPayloadFactory.ActiveParticipation(
            EVENT_ID,
            participationNumber: 1,
            id: 1,
            startTime: new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.Zero)
        );
        var ranking = new BsonDocument
        {
            { "_id", 11 },
            { "TenantId", "nts" },
            { "EventId", EVENT_ID },
            { "Name", "Ranking" },
            { "Category", "Senior" },
            {
                "Entries",
                new BsonArray
                {
                    new BsonDocument("Participation", ParticipationModel.MapFrom(participation).ToBsonDocument()),
                }
            },
        };
        return Insert("event_rankings", WithoutVersions(ranking));
    }

    Task Insert(string collection, BsonDocument document)
    {
        return _database.GetCollection<BsonDocument>(collection).InsertOneAsync(document);
    }

    Task<BsonDocument> Read(string collection, int id)
    {
        return _database.GetCollection<BsonDocument>(collection).Find(new BsonDocument("_id", id)).SingleAsync();
    }

    static BsonDocument ConfigureEventDocument()
    {
        var country = new Country(1, "Bulgaria", "BG", null, null);
        var athlete = new Athlete("Test Rider", null, null, country, null);
        var combination = new Setup.Combination(1, athlete, new Horse("Test Horse", null, null), 2);
        var loop = new Setup.Loop(30, 3);
        var competition = new Setup.Competition(
            "Competition",
            false,
            new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.Zero),
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            [new Setup.Phase(loop, 15, null, 4)],
            [new Setup.Participation(false, combination, ParticipationCategory.Senior, null, null, 5)],
            6
        );
        var configured = new ConfigureEvent(
            "Event",
            "Location",
            country,
            null,
            [competition],
            [],
            [loop],
            [combination],
            EVENT_ID
        );
        var model = new ConfigureEventModel();
        model.MapFrom(configured);
        return model.ToBsonDocument();
    }

    static BsonDocument WithoutVersions(BsonDocument document)
    {
        document.Remove("DomainVersion");
        foreach (var value in document.Values)
        {
            if (value is BsonDocument child)
            {
                WithoutVersions(child);
            }
            else if (value is BsonArray list)
            {
                list.OfType<BsonDocument>().ToList().ForEach(x => WithoutVersions(x));
            }
        }
        return document;
    }
}
