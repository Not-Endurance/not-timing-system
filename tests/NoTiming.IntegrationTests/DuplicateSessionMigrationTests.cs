using MongoDB.Bson;
using MongoDB.Driver;
using NoTiming.IntegrationTests.Infrastructure;
using Testcontainers.MongoDb;

namespace NoTiming.IntegrationTests;

/// <summary>Runs the migration, as CD does, on sessions that two devices created at the same moment.</summary>
public sealed class DuplicateSessionMigrationTests : IAsyncLifetime
{
    const string SESSIONS = "event_user_sessions";

    readonly RepositoryPaths _paths = RepositoryPaths.Discover();
    readonly MongoDbContainer _mongo = new MongoDbBuilder().WithImage("mongo:6.0").Build();
    IMongoDatabase _database = default!;

    public async Task InitializeAsync()
    {
        await _mongo.StartAsync();
        _database = new MongoClient(_mongo.GetConnectionString()).GetDatabase("nts");
    }

    public async Task DisposeAsync()
    {
        await _mongo.DisposeAsync();
    }

    [Fact]
    public async Task Up_WhenAPersonHasTwoSessionsForAnEvent_ShouldKeepEveryTimeInOne()
    {
        await Insert("5", 1, history: [At(1, "11:00:00")], selections: [At(2, "11:00:05"), At(3, null)]);
        await Insert("5", 1, history: [], selections: [At(1, "11:00:00"), At(2, "11:00:03"), At(3, "11:00:07")]);
        await Insert("5", 2, history: [], selections: [At(9, null)]);

        await MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString());

        var sessions = await Sessions().Find(new BsonDocument()).ToListAsync();
        Assert.Equal(2, sessions.Count);
        var state = sessions.Single(x => x["EventId"] == 1)["State"];
        Assert.Single(state["SnapshotHistory"].AsBsonArray);
        Assert.Equal(
            ["2 11:00:03", "3 11:00:07"],
            state["SnapshotSelections"].AsBsonArray.Select(x => $"{x["Number"]} {x["Timestamp"]}").Order()
        );
    }

    [Fact]
    public async Task Up_WhenItHasRun_ShouldRefuseASecondSession()
    {
        await MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString());
        await Insert("5", 1, [], []);

        var insert = () => Insert("5", 1, [], []);

        await Assert.ThrowsAsync<MongoWriteException>(insert);
    }

    [Fact]
    public async Task Up_WhenItIsADryRun_ShouldWriteNothing()
    {
        await Insert("5", 1, [], []);
        await Insert("5", 1, [], []);
        await MarkEarlierMigrationsApplied();

        var run = () => MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString(), isDryRun: true);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(run);
        Assert.Contains("1 duplicate sessions merged", failure.Message);
        Assert.Equal(2, await Sessions().CountDocumentsAsync(new BsonDocument()));
    }

    /// <summary>A dry run stops at the first pending migration that supports it, so the earlier ones count as applied.</summary>
    async Task MarkEarlierMigrationsApplied()
    {
        var earlier = Directory
            .GetFiles(Path.Combine(_paths.Root, "database", "migrations"), "*.js")
            .Select(x => Path.GetFileName(x))
            .Where(x => !x.Contains("one-session-per-person-and-event"));
        await _database
            .GetCollection<BsonDocument>("changelog")
            .InsertManyAsync(
                earlier.Select(x => new BsonDocument { { "fileName", x }, { "appliedAt", DateTime.UnixEpoch } })
            );
    }

    IMongoCollection<BsonDocument> Sessions()
    {
        return _database.GetCollection<BsonDocument>(SESSIONS);
    }

    Task Insert(string user, int eventId, BsonDocument[] history, BsonDocument[] selections)
    {
        var groups = history.Select(x => new BsonDocument
        {
            {
                "Entries",
                new BsonArray { x }
            },
            { "Type", "Arrive" },
        });
        return Sessions()
            .InsertOneAsync(
                new BsonDocument
                {
                    { "Id", 5 },
                    { "UserIdentifier", user },
                    { "EventId", eventId },
                    {
                        "State",
                        new BsonDocument
                        {
                            { "SnapshotHistory", new BsonArray(groups) },
                            { "SnapshotSelections", new BsonArray(selections) },
                        }
                    },
                }
            );
    }

    /// <summary>As the app stores it: a time that is not there is left out.</summary>
    static BsonDocument At(int number, string? time)
    {
        var snapshot = new BsonDocument { { "Number", number }, { "Name", "Rider" } };
        return time == null ? snapshot : snapshot.Add("Timestamp", time);
    }
}
