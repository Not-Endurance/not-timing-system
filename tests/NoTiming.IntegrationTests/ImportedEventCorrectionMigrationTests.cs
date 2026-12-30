using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using NC.Storage.Mongo;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Enums;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;
using Testcontainers.MongoDb;

namespace NoTiming.IntegrationTests;

/// <summary>Runs the migration, as CD does, on events that were imported with mistakes, and on one that was lost.</summary>
public sealed class ImportedEventCorrectionMigrationTests : IAsyncLifetime
{
    const string MIGRATION = "20261230120000-correct-imported-events.js";
    const int VAKAREL_2024 = 1418514499;
    const int SHUMEN_JUNE_2022 = 238616552;
    const int SHUMEN_CEI_2022 = 388909985;
    const int ASENOVGRAD_2024 = 1178656861;
    const int ASENOVGRAD_2025 = 1324868820;
    const int CLUB = 467487397;
    static readonly DateTime VAKAREL_START = new(2024, 4, 27, 4, 0, 0, DateTimeKind.Utc);

    readonly RepositoryPaths _paths = RepositoryPaths.Discover();
    readonly MongoDbContainer _mongo = new MongoDbBuilder().WithImage("mongo:6.0").Build();
    IMongoDatabase _database = default!;

    public async Task InitializeAsync()
    {
        MongoConventions.Register();
        await _mongo.StartAsync();
        _database = new MongoClient(_mongo.GetConnectionString()).GetDatabase("nts");
        foreach (var id in ClubIds())
        {
            await Insert(
                "clubs",
                new BsonDocument
                {
                    { "_id", id },
                    { "TenantId", "nts" },
                    { "Name", $"Club {id}" },
                }
            );
        }
    }

    public async Task DisposeAsync()
    {
        await _mongo.DisposeAsync();
    }

    [Fact]
    public async Task Up_WhenTimesAreAnHourLate_ShouldMoveThemAndKeepTheIntervals()
    {
        var arrived = VAKAREL_START.AddHours(2);
        await SeedParticipation(1, VAKAREL_2024, 19, VAKAREL_START.AddHours(1), x => Arrive(x, 0, arrived.AddHours(1)));

        await Migrate();

        var participation = await ReadParticipation(1);
        Assert.Equal(VAKAREL_START, participation.Phases[0].StartTime!.Value.UtcDateTime);
        Assert.Equal(arrived, participation.Phases[0].ArriveTime!.Value.UtcDateTime);
        Assert.Equal(TimeSpan.FromHours(2), participation.Phases[0].LoopInterval);
    }

    [Fact]
    public async Task Up_WhenRunAgain_ShouldNotMoveTheTimesTwice()
    {
        await SeedParticipation(1, VAKAREL_2024, 19, VAKAREL_START.AddHours(1));
        await Migrate();
        await ForgetThisMigration();

        await Migrate();

        Assert.Equal(VAKAREL_START, (await ReadParticipation(1)).Phases[0].StartTime!.Value.UtcDateTime);
    }

    [Fact]
    public async Task Up_WhenAStartIsUnexpected_ShouldStopWithoutWriting()
    {
        await SeedParticipation(1, VAKAREL_2024, 19, VAKAREL_START.AddHours(1));
        await SeedParticipation(2, VAKAREL_2024, 29, VAKAREL_START.AddHours(2));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate());

        Assert.Contains($"Event {VAKAREL_2024}, number 29 starts at", exception.Message);
        Assert.Equal(VAKAREL_START.AddHours(1), (await ReadParticipation(1)).Phases[0].StartTime!.Value.UtcDateTime);
    }

    [Fact]
    public async Task Up_WhenImportLostValues_ShouldRestoreCategoryDistanceClubAndRole()
    {
        await SeedParticipation(
            1,
            VAKAREL_2024,
            19,
            VAKAREL_START.AddHours(1),
            x =>
            {
                x["Category"] = "0";
                x["Combination"]["Distance"] = "400";
            }
        );
        await SeedRanking(11, VAKAREL_2024, "Senior", (1, 1));
        await SeedRanking(12, VAKAREL_2024, "JuniorOrYoungAdult", (1, 1));
        await SeedOfficial(1850457636, VAKAREL_2024, "VeterinaryCommissionMember");

        await Migrate();

        var participation = await ReadParticipation(1);
        Assert.Equal(ParticipationCategory.JuniorOrYoungAdult, participation.Category);
        Assert.Equal("40", participation.Combination.Distance);
        Assert.Equal(
            (CLUB, $"Club {CLUB}"),
            (participation.Combination.Athlete.Club!.Id, participation.Combination.Athlete.Club.Name)
        );
        Assert.Equal(OfficialRole.GroundJuryPresident, (await ReadOfficial(1850457636)).Role);
    }

    [Fact]
    public async Task Up_WhenAPresentationIsCorrected_ShouldMoveTheNextStart()
    {
        // The published result has 9:07:06 local time, and the import has 9:07:12.
        var start = new DateTime(2022, 6, 25, 3, 30, 0, DateTimeKind.Utc);
        await SeedThreePhases(
            6,
            SHUMEN_CEI_2022,
            6,
            start.AddHours(1),
            x =>
            {
                Arrive(x, 0, June2022(25, 7, 3, 8), June2022(25, 7, 7, 12));
                x["Phases"][1]["StartTime"] = June2022(25, 7, 47, 12);
            }
        );

        await Migrate();

        var phases = (await ReadParticipation(6)).MapToEntity().Phases;
        Assert.Equal(June2022(25, 6, 7, 6), phases[0].PresentTime!.ToDateTimeOffset().UtcDateTime);
        Assert.Equal(June2022(25, 6, 47, 6), phases[1].StartTime!.ToDateTimeOffset().UtcDateTime);
        Assert.Equal(June2022(25, 6, 47, 6), phases[0].GetOutTime()!.ToDateTimeOffset().UtcDateTime);
    }

    [Fact]
    public async Task Up_WhenARiderHasNoTimes_ShouldTakeThePublishedResult()
    {
        await SeedTwoPhases(26, SHUMEN_JUNE_2022, 26, null);
        await SeedTwoPhases(69, SHUMEN_JUNE_2022, 69, null);
        await SeedRanking(2140632000, SHUMEN_JUNE_2022, "Senior", (26, 1), (69, 3));

        await Migrate();

        var finished = (await ReadParticipation(69)).MapToEntity();
        Assert.True(finished.IsComplete());
        Assert.Equal(June2022(26, 9, 6, 25), finished.Phases[1].ArriveTime!.ToDateTimeOffset().UtcDateTime);
        AssertFailedToQualify((await ReadParticipation(26)).MapToEntity(), FailToQualifyCode.GA);
        Assert.Equal([(26, 4), (69, 1)], await ReadPlaces(2140632000));
    }

    [Fact]
    public async Task Up_WhenEliminationsDiffer_ShouldTakeThePublishedCode()
    {
        await SeedThreePhases(1, SHUMEN_CEI_2022, 22, June2022(25, 4, 30, 0));
        await SeedParticipation(2, 1471158099, 80, new DateTime(2023, 5, 13, 5, 30, 0, DateTimeKind.Utc));

        await Migrate();

        AssertFailedToQualify((await ReadParticipation(1)).MapToEntity(), FailToQualifyCode.ME);
        AssertFailedToQualify((await ReadParticipation(2)).MapToEntity(), FailToQualifyCode.FTC);
    }

    [Fact]
    public async Task Up_WhenARiderWasRankedAsAChild_ShouldMakeThemACompanion()
    {
        await SeedParticipation(5000, ASENOVGRAD_2024, 51, VAKAREL_START, x => x["Category"] = "0");
        await SeedRanking(8, ASENOVGRAD_2024, "Children", (5000, 1));

        await Migrate();

        Assert.Equal(ParticipationCategory.Companion, (await ReadParticipation(5000)).Category);
        Assert.Equal(ParticipationCategory.Companion, (await ReadRanking(8)).Category);
    }

    [Fact]
    public async Task Up_WhenAnotherEventIsStored_ShouldLeaveItAlone()
    {
        await SeedParticipation(1, 1970, 19, VAKAREL_START);
        await SeedRanking(7, 1970, "Children", (1, 1));
        await SeedOfficial(1, 1970, "Steward");
        var before = await ReadAll();

        await Migrate();

        Assert.Equal(before, await ReadAll());
        Assert.Empty(await Find("event_informations", ASENOVGRAD_2025));
    }

    [Fact]
    public async Task Up_WhenAsenovgrad2025IsMissing_ShouldRestoreItWithTheNamesOfOtherDocuments()
    {
        await SeedNamesOfRestoredEvent();

        await Migrate();

        var stored = await _database
            .GetCollection<ParticipationModel>("event_participations")
            .Find(x => x.EventId == ASENOVGRAD_2025)
            .ToListAsync();
        var participations = stored.Select(x => x.MapToEntity()).ToDictionary(x => x.Combination.Number);
        Assert.Equal(26, participations.Count);
        var winner = participations[2];
        Assert.Equal("Rider 1562802156", winner.Combination.Athlete.Name);
        Assert.Equal(1876396920, winner.Combination.Athlete.Club!.Id);
        Assert.Equal(
            new DateTime(2025, 10, 25, 11, 2, 54, DateTimeKind.Utc),
            winner.Phases[2].ArriveTime!.ToDateTimeOffset().UtcDateTime,
            TimeSpan.FromSeconds(1)
        );
        Assert.IsType<FinishedNotRanked>(participations[76].Eliminated);

        var rankings = await _database
            .GetCollection<BsonDocument>("event_rankings")
            .Find(new BsonDocument("EventId", ASENOVGRAD_2025))
            .ToListAsync();
        Assert.Equal(8, rankings.Count);
        var rankedIds = rankings.SelectMany(x => x["Entries"].AsBsonArray).Select(x => x["ParticipationId"].AsInt32);
        Assert.All(rankedIds, x => Assert.Contains(stored, y => y.Id == x));

        var officials = await _database
            .GetCollection<OfficialModel>("event_officials")
            .Find(x => x.EventId == ASENOVGRAD_2025)
            .ToListAsync();
        Assert.Equal(6, officials.Count);
        Assert.All(officials, x => Assert.StartsWith("Official ", x.MapToEntity().Name));

        var information = await _database
            .GetCollection<EventInformationModel>("event_informations")
            .Find(x => x.Id == ASENOVGRAD_2025)
            .SingleAsync();
        Assert.Equal(ASENOVGRAD_2025, information.MapToEntity().Id);
    }

    [Fact]
    public async Task Up_WhenAnOldCopyHasNoId_ShouldGiveItTheRestoredRidersId()
    {
        await SeedNamesOfRestoredEvent(x => x["Combination"]["Athlete"]["_id"] = 0);

        await Migrate();

        Assert.Equal(278618377, (await ReadParticipation(1562802156)).Combination.Athlete.Id);
        Assert.Equal(278618377, (await ReadParticipation(2132531145)).Combination.Athlete.Id);
    }

    [Fact]
    public async Task Up_WhenAsenovgrad2025IsStored_ShouldNotReplaceIt()
    {
        await Migrate();
        await ForgetThisMigration();
        await SeedNamesOfRestoredEvent();
        await Insert("event_informations", new BsonDocument { { "_id", ASENOVGRAD_2025 }, { "Name", "Stored" } });

        await Migrate();

        Assert.Empty(await Find("event_participations", 2132531145));
        Assert.Equal("Stored", Assert.Single(await Find("event_informations", ASENOVGRAD_2025))["Name"].AsString);
    }

    [Fact]
    public async Task Up_WhenOnlySomeNamesAreStored_ShouldStopWithoutWriting()
    {
        await SeedParticipation(1562802156, 1970, 1, VAKAREL_START);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate());

        Assert.Contains($"Event {ASENOVGRAD_2025} can't be restored", exception.Message);
        Assert.Empty(await Find("event_participations", 2132531145));
    }

    [Fact]
    public async Task Up_WhenAnEventIsLive_ShouldStopWithoutWriting()
    {
        await Migrate();
        await ForgetThisMigration();
        await SeedParticipation(1, VAKAREL_2024, 19, VAKAREL_START.AddHours(1));
        await Insert(
            "event_informations",
            new BsonDocument
            {
                { "_id", 1970 },
                { "IsActive", true },
                { "EndDay", DateTime.UtcNow.AddDays(1) },
            }
        );

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate());

        Assert.Contains("Event 1970 is live", exception.Message);
        Assert.Equal(VAKAREL_START.AddHours(1), (await ReadParticipation(1)).Phases[0].StartTime!.Value.UtcDateTime);
    }

    [Fact]
    public async Task Up_WhenDryRun_ShouldCountChangesWithoutWriting()
    {
        await Migrate();
        await ForgetThisMigration();
        await SeedParticipation(1, VAKAREL_2024, 19, VAKAREL_START.AddHours(1));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate(isDryRun: true));

        Assert.Contains("event_participations: 1 corrected", exception.Message);
        Assert.Equal(VAKAREL_START.AddHours(1), (await ReadParticipation(1)).Phases[0].StartTime!.Value.UtcDateTime);
    }

    Task Migrate(bool isDryRun = false)
    {
        return MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString(), isDryRun);
    }

    // So that the next run only runs this migration, and runs it again.
    Task ForgetThisMigration()
    {
        return _database
            .GetCollection<BsonDocument>("changelog")
            .DeleteOneAsync(new BsonDocument("fileName", MIGRATION));
    }

    // The restored event refers to other participations and officials for its names.
    async Task SeedNamesOfRestoredEvent(Action<BsonDocument>? change = null)
    {
        using var restored = JsonDocument.Parse(
            await File.ReadAllTextAsync(Path.Combine(_paths.Root, "database", "data", "asenovgrad-2025.json"))
        );
        var participationIds = restored
            .RootElement.GetProperty("participations")
            .EnumerateArray()
            .Select(x => x.GetProperty("Combination"))
            .SelectMany(x => new[] { x.GetProperty("Athlete"), x.GetProperty("Horse") })
            .Where(x => x.TryGetProperty("SameAs", out _))
            .Select(x => x.GetProperty("SameAs").GetInt32())
            .Distinct();
        foreach (var id in participationIds)
        {
            await SeedParticipation(
                id,
                1970,
                1,
                VAKAREL_START,
                x =>
                {
                    x["Combination"]["Athlete"]["Name"] = $"Rider {id}";
                    change?.Invoke(x);
                }
            );
        }
        var officialIds = restored
            .RootElement.GetProperty("officials")
            .EnumerateArray()
            .Select(x => x.GetProperty("SameNameAs").GetInt32())
            .Distinct();
        foreach (var id in officialIds)
        {
            await SeedOfficial(id, 1970, "Steward");
        }
    }

    Task SeedParticipation(int id, int eventId, int number, DateTime start, Action<BsonDocument>? change = null)
    {
        var participation = IntegrationPayloadFactory.ActiveParticipation(
            eventId,
            number,
            id: id % 1_000_000,
            startTime: new DateTimeOffset(start)
        );
        return SeedParticipation(id, participation, change);
    }

    Task SeedTwoPhases(int id, int eventId, int number, DateTime? start, Action<BsonDocument>? change = null)
    {
        var participation = IntegrationPayloadFactory.TwoPhaseParticipation(
            eventId,
            number,
            id,
            startTime: start == null ? null : new DateTimeOffset(start.Value)
        );
        return SeedParticipation(
            id,
            participation,
            x =>
            {
                x["Phases"][0]["Rest"] = 40;
                if (start == null)
                {
                    x["Phases"][0]["StartTime"] = BsonNull.Value;
                }
                change?.Invoke(x);
            }
        );
    }

    Task SeedThreePhases(int id, int eventId, int number, DateTime start, Action<BsonDocument>? change = null)
    {
        return SeedTwoPhases(
            id,
            eventId,
            number,
            start,
            x =>
            {
                var last = x["Phases"][1].DeepClone().AsBsonDocument;
                last["_id"] = last["_id"].AsInt32 + 1;
                x["Phases"].AsBsonArray.Add(last);
                x["Phases"][1]["Rest"] = 40;
                x["Phases"][1]["IsFinal"] = false;
                change?.Invoke(x);
            }
        );
    }

    Task SeedParticipation(int id, Participation participation, Action<BsonDocument>? change)
    {
        var document = ParticipationModel.MapFrom(participation).ToBsonDocument();
        document["_id"] = id;
        change?.Invoke(document);
        return Insert("event_participations", document);
    }

    Task SeedRanking(int id, int eventId, string category, params (int ParticipationId, int Rank)[] entries)
    {
        return Insert(
            "event_rankings",
            new BsonDocument
            {
                { "_id", id },
                { "DomainVersion", 2 },
                { "TenantId", "nts" },
                { "EventId", eventId },
                { "Name", $"Ranking {id}" },
                { "EnglishNames", true },
                { "Category", category },
                {
                    "Entries",
                    new BsonArray(
                        entries.Select(x => new BsonDocument
                        {
                            { "DomainVersion", 2 },
                            { "ParticipationId", x.ParticipationId },
                            { "Rank", x.Rank },
                            { "IsNotRanked", false },
                        })
                    )
                },
            }
        );
    }

    Task SeedOfficial(int id, int eventId, string role)
    {
        return Insert(
            "event_officials",
            new BsonDocument
            {
                { "_id", id },
                { "DomainVersion", 1 },
                { "TenantId", "nts" },
                { "EventId", eventId },
                { "Name", $"Official {id}" },
                { "Role", role },
            }
        );
    }

    Task Insert(string collection, BsonDocument document)
    {
        return _database.GetCollection<BsonDocument>(collection).InsertOneAsync(document);
    }

    Task<List<BsonDocument>> Find(string collection, int id)
    {
        return _database.GetCollection<BsonDocument>(collection).Find(new BsonDocument("_id", id)).ToListAsync();
    }

    Task<ParticipationModel> ReadParticipation(int id)
    {
        return _database.GetCollection<ParticipationModel>("event_participations").Find(x => x.Id == id).SingleAsync();
    }

    Task<RankingModel> ReadRanking(int id)
    {
        return _database.GetCollection<RankingModel>("event_rankings").Find(x => x.Id == id).SingleAsync();
    }

    Task<OfficialModel> ReadOfficial(int id)
    {
        return _database.GetCollection<OfficialModel>("event_officials").Find(x => x.Id == id).SingleAsync();
    }

    async Task<(int, int)[]> ReadPlaces(int rankingId)
    {
        var ranking = Assert.Single(await Find("event_rankings", rankingId));
        return ranking["Entries"].AsBsonArray.Select(x => (x["ParticipationId"].AsInt32, x["Rank"].AsInt32)).ToArray();
    }

    async Task<string> ReadAll()
    {
        var stored = new List<BsonDocument>();
        foreach (var collection in new[] { "event_participations", "event_rankings", "event_officials" })
        {
            stored.AddRange(
                await _database.GetCollection<BsonDocument>(collection).Find(new BsonDocument()).ToListAsync()
            );
        }
        return new BsonArray(stored).ToJson();
    }

    static void Arrive(BsonDocument participation, int phase, DateTime arrived, DateTime? presented = null)
    {
        participation["Phases"][phase]["ArriveTime"] = arrived;
        participation["Phases"][phase]["PresentTime"] = presented ?? arrived.AddMinutes(5);
        participation["Phases"][phase]["LoopInterval"] = "02:00:00";
    }

    static void AssertFailedToQualify(Participation participation, FailToQualifyCode code)
    {
        Assert.Equal([code], Assert.IsType<FailedToQualify>(participation.Eliminated).FtqCodes);
    }

    static DateTime June2022(int day, int hour, int minute, int second)
    {
        return new DateTime(2022, 6, day, hour, minute, second, DateTimeKind.Utc);
    }

    static int[] ClubIds()
    {
        return
        [
            218812614,
            321482444,
            446901959,
            CLUB,
            829426604,
            1085490025,
            1520804049,
            1579319775,
            1664191440,
            1876396920,
            2100821768,
        ];
    }
}
