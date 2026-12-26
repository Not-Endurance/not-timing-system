using MongoDB.Bson;
using MongoDB.Driver;
using NC.Serialization.JSON;
using NC.Storage.Mongo;
using NC.Structures;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using Testcontainers.MongoDb;

namespace NoTiming.IntegrationTests;

/// <summary>Runs the migration, as CD does, on rankings and handouts that hold copies of their participations.</summary>
public sealed class ParticipationPointerMigrationTests : IAsyncLifetime
{
    const int EVENT_ID = 1950;
    static readonly DateTime ARRIVED_AT = new(2026, 5, 1, 9, 30, 0, DateTimeKind.Utc);
    static readonly DateTime CORRECTED_ARRIVAL = new(2026, 5, 1, 9, 45, 0, DateTimeKind.Utc);
    static readonly DateTime PRESENTED_AT = new(2026, 5, 1, 9, 50, 0, DateTimeKind.Utc);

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
    public async Task Up_WhenRankingHoldsACorrection_ShouldMoveItToTheParticipation()
    {
        await SeedParticipation(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT);
        await SeedRanking(
            11,
            Copy(
                1,
                x =>
                {
                    Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL;
                    x["Combination"]["Athlete"]["FeiId"] = "10012345";
                }
            )
        );
        // This ranking never got the correction, so it equals the participation and must not undo it.
        await SeedRanking(12, Copy(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT));

        await Migrate();

        var participation = await Read("event_participations", 1);
        Assert.Equal(CORRECTED_ARRIVAL, Phase(participation)["ArriveTime"].ToUniversalTime());
        Assert.Equal("10012345", participation["Combination"]["Athlete"]["FeiId"].AsString);
        Assert.False(participation.Contains("PointersMerged"));
    }

    [Fact]
    public async Task Up_WhenRankingOnlyLacksAValue_ShouldKeepTheParticipationsValue()
    {
        await SeedParticipation(
            1,
            x =>
            {
                Phase(x)["ArriveTime"] = ARRIVED_AT;
                Phase(x)["PresentTime"] = PRESENTED_AT;
            }
        );
        await SeedRanking(11, Copy(1, x => Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL));

        await Migrate();

        var phase = Phase(await Read("event_participations", 1));
        Assert.Equal(CORRECTED_ARRIVAL, phase["ArriveTime"].ToUniversalTime());
        Assert.Equal(PRESENTED_AT, phase["PresentTime"].ToUniversalTime());
    }

    [Fact]
    public async Task Up_WhenParticipationHasPendingNotices_ShouldKeepThem()
    {
        await SeedParticipation(
            1,
            x => x["PendingNotices"] = new BsonArray { new BsonDocument("WriterId", "client") }
        );
        await SeedRanking(11, Copy(1, x => x["PendingNotices"] = new BsonArray()));

        await Migrate();

        Assert.Single((await Read("event_participations", 1))["PendingNotices"].AsBsonArray);
    }

    [Fact]
    public async Task Up_WhenHandoutDiffers_ShouldIgnoreItsCopy()
    {
        await SeedParticipation(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT);
        await SeedHandout(21, Copy(1, x => Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL));

        await Migrate();

        Assert.Equal(
            ARRIVED_AT,
            Phase(await Read("event_participations", 1))["ArriveTime"].ToUniversalTime()
        );
        var handout = await Read("event_handouts", 21);
        Assert.Equal(1, handout["ParticipationId"].AsInt32);
        Assert.False(handout.Contains("Participation"));
    }

    [Fact]
    public async Task Up_WhenRankingsHoldDifferentCorrections_ShouldStopWithoutWriting()
    {
        await SeedParticipation(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT);
        await SeedRanking(11, Copy(1, x => Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL));
        await SeedRanking(12, Copy(1, x => Phase(x)["ArriveTime"] = PRESENTED_AT));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate());

        Assert.Contains("hold different values for phase 1 ArriveTime", exception.Message);
        await AssertNothingConverted(11);
    }

    [Fact]
    public async Task Up_WhenOnlyTheParticipationIsEliminated_ShouldStopWithoutWriting()
    {
        await SeedParticipation(1, _ => { }, isEliminated: true);
        await SeedRanking(11, Copy(1, _ => { }));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate());

        Assert.Contains("the participation is eliminated but the ranking's copy is not", exception.Message);
        await AssertNothingConverted(11);
    }

    [Fact]
    public async Task Up_WhenDryRun_ShouldListDifferencesWithoutWriting()
    {
        await MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString());
        await _database.GetCollection<BsonDocument>("changelog").DeleteOneAsync(IsPointerMigration());
        await SeedParticipation(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT);
        await SeedRanking(11, Copy(1, x => Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate(isDryRun: true));

        Assert.Contains("number 1, ranking 11, phase 1 ArriveTime", exception.Message);
        Assert.Contains("2026-05-01T09:45:00.000Z", exception.Message);
        await AssertNothingConverted(11);
    }

    [Fact]
    public async Task Up_WhenInterrupted_ShouldFinishWithoutUndoingACorrection()
    {
        await MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString());
        await _database.GetCollection<BsonDocument>("changelog").DeleteOneAsync(IsPointerMigration());
        // The participation already took ranking 11's correction, and neither ranking was converted yet.
        await SeedParticipation(
            1,
            x =>
            {
                Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL;
                x["PointersMerged"] = true;
            }
        );
        await SeedRanking(11, Copy(1, x => Phase(x)["ArriveTime"] = CORRECTED_ARRIVAL));
        await SeedRanking(12, Copy(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT));

        await Migrate();

        var participation = await Read("event_participations", 1);
        Assert.Equal(CORRECTED_ARRIVAL, Phase(participation)["ArriveTime"].ToUniversalTime());
        Assert.False(participation.Contains("PointersMerged"));
    }

    [Fact]
    public async Task Up_WhenParticipationIsMissing_ShouldRestoreItAndTheApiShouldReadTheRanking()
    {
        await SeedRanking(11, Copy(1, x => Phase(x)["ArriveTime"] = ARRIVED_AT));

        await Migrate();

        await using var noTiming = new NoTimingProcess(
            _paths,
            PortAllocator.GetFreeTcpPort(),
            _mongo.GetConnectionString()
        );
        await noTiming.Start();
        using var http = new HttpClient { BaseAddress = noTiming.BaseUrl };
        var json = await http.GetStringAsync($"api/rankings?$filter=EventId eq {EVENT_ID}");
        var ranking = Assert.Single(json.FromJson<Result<RankingModel[]>>().Data!).MapToEntity();
        var participation = Assert.Single(ranking.Entries).Participation;
        Assert.Equal(1, participation.Id);
        Assert.Equal(ARRIVED_AT, participation.Phases.First().ArriveTime!.ToDateTimeOffset().UtcDateTime);
    }

    Task Migrate(bool isDryRun = false)
    {
        return MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString(), isDryRun);
    }

    Task SeedParticipation(int id, Action<BsonDocument> change, bool isEliminated = false)
    {
        return Insert("event_participations", Copy(id, change, isEliminated));
    }

    Task SeedRanking(int id, BsonDocument copy)
    {
        return Insert(
            "event_rankings",
            new BsonDocument
            {
                { "_id", id },
                { "DomainVersion", 1 },
                { "TenantId", "nts" },
                { "EventId", EVENT_ID },
                { "Name", $"Ranking {id}" },
                { "EnglishNames", true },
                { "Category", "Senior" },
                {
                    "Entries",
                    new BsonArray
                    {
                        new BsonDocument
                        {
                            { "DomainVersion", 1 },
                            { "Participation", copy },
                            { "Rank", 1 },
                            { "IsNotRanked", false },
                        },
                    }
                },
            }
        );
    }

    Task SeedHandout(int id, BsonDocument copy)
    {
        return Insert(
            "event_handouts",
            new BsonDocument
            {
                { "_id", id },
                { "DomainVersion", 1 },
                { "TenantId", "nts" },
                { "EventId", EVENT_ID },
                { "Participation", copy },
            }
        );
    }

    async Task AssertNothingConverted(int rankingId)
    {
        var entry = (await Read("event_rankings", rankingId))["Entries"][0].AsBsonDocument;
        Assert.True(entry.Contains("Participation"));
        Assert.False(entry.Contains("ParticipationId"));
        Assert.False((await Read("event_participations", 1)).Contains("PointersMerged"));
    }

    Task Insert(string collection, BsonDocument document)
    {
        return _database.GetCollection<BsonDocument>(collection).InsertOneAsync(document);
    }

    Task<BsonDocument> Read(string collection, int id)
    {
        return _database.GetCollection<BsonDocument>(collection).Find(new BsonDocument("_id", id)).SingleAsync();
    }

    static BsonDocument IsPointerMigration()
    {
        return new BsonDocument("fileName", "20261226120000-participation-pointers.js");
    }

    static BsonDocument Copy(int id, Action<BsonDocument> change, bool isEliminated = false)
    {
        var participation = IntegrationPayloadFactory.ActiveParticipation(
            EVENT_ID,
            participationNumber: id,
            id: id,
            startTime: new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.Zero)
        );
        if (isEliminated)
        {
            participation.Withdraw();
        }
        var document = ParticipationModel.MapFrom(participation).ToBsonDocument();
        change(document);
        return document;
    }

    static BsonDocument Phase(BsonDocument participation)
    {
        return participation["Phases"][0].AsBsonDocument;
    }
}
