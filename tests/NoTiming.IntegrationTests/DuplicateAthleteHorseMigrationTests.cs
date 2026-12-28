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
using CombinationModel = NoTiming.Application.Contracts.Core.Models.CombinationModel;
using CountryModel = NoTiming.Application.Contracts.Shared.Models.CountryModel;
using ParticipationModel = NoTiming.Application.Contracts.Core.Models.ParticipationModel;
using Setup = NoTiming.Domain.Setup.Aggregates.ConfigureEvents;

namespace NoTiming.IntegrationTests;

/// <summary>Runs the migration, as CD does, on athletes and horses that were stored once for each event.</summary>
public sealed class DuplicateAthleteHorseMigrationTests : IAsyncLifetime
{
    const string MIGRATION = "20261228120000-merge-duplicate-athletes-horses.js";
    const int FIRST_EVENT = 1960;
    const int SECOND_EVENT = 1961;
    const int TEST_EVENT = 428335793;
    static readonly Country BULGARIA = new(1, "Bulgaria", "BG", "BUL", "bg-BG");
    static readonly Country ROMANIA = new(2, "Romania", "ROU", "ROU", "ro-RO");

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
    public async Task Up_WhenNamesMatch_ShouldMergeRecordsAndRepointParticipations()
    {
        await SeedAthlete(1, "Ivan  Petrov ");
        await SeedAthlete(2, "ivan petrov", feiId: "10012345");
        await SeedAthlete(3, "Maria Petrova");
        await SeedHorse(11, "Karina");
        await SeedHorse(12, "KARINA", feiId: "105AB12");
        await SeedParticipation(FIRST_EVENT, 1, athleteId: 1, "Ivan  Petrov ", horseId: 11, "Karina");
        await SeedParticipation(SECOND_EVENT, 1, athleteId: 2, "ivan petrov", horseId: 12, "KARINA");

        await Migrate();

        Assert.Equal([2, 3], await Ids("athletes"));
        Assert.Equal([12], await Ids("horses"));
        var combination = await ReadCombination(FIRST_EVENT, 1);
        Assert.Equal(2, combination.Athlete.Id);
        Assert.Equal(12, combination.Horse.Id);
        // The event keeps the name it was held with.
        Assert.Equal("Ivan  Petrov ", combination.Athlete.Name);
    }

    [Fact]
    public async Task Up_WhenOnlyADuplicateHasAValue_ShouldMoveItToTheRecordThatStays()
    {
        await SeedAthlete(1, "Ivan Petrov", feiId: "10012345");
        await SeedAthlete(2, "Ivan Petrov", nameEnglish: "Ivan Petrov EN");

        await Migrate();

        var athlete = await _database.GetCollection<AthleteModel>("athletes").Find(x => true).SingleAsync();
        Assert.Equal(1, athlete.Id);
        Assert.Equal("10012345", athlete.FeiId);
        Assert.Equal("Ivan Petrov EN", athlete.NameEnglish);
    }

    [Fact]
    public async Task Up_WhenEventSetupUsesADuplicate_ShouldRepointEveryCombination()
    {
        await SeedAthlete(1, "Ivan Petrov", feiId: "10012345");
        await SeedAthlete(2, "Ivan Petrov");
        await SeedHorse(11, "Karina", feiId: "105AB12");
        await SeedHorse(12, "Karina");
        await SeedSetup(FIRST_EVENT, (1, 2, "Ivan Petrov", 12, "Karina"));

        await Migrate();

        var configured = await ReadSetup(FIRST_EVENT);
        var listed = Assert.Single(configured.Combinations);
        var competing = Assert.Single(Assert.Single(configured.Competitions).Participations).Combination;
        Assert.Equal((1, 11), (listed.Athlete.Id, listed.Horse.Id));
        Assert.Equal((1, 11), (competing.Athlete.Id, competing.Horse.Id));
    }

    [Fact]
    public async Task Up_WhenDuplicatesStartInTheSameEvent_ShouldKeepThemSoTheEventStillLoads()
    {
        await SeedAthlete(1, "Ivan Petrov");
        await SeedAthlete(2, "Ivan Petrov");
        await SeedHorse(11, "Karina");
        await SeedHorse(12, "Karina");
        await SeedSetup(FIRST_EVENT, (1, 1, "Ivan Petrov", 11, "Karina"), (2, 2, "Ivan Petrov", 12, "Karina"));

        await Migrate();

        Assert.Equal([1, 2], await Ids("athletes"));
        Assert.Equal([11, 12], await Ids("horses"));
        Assert.Equal(2, (await ReadSetup(FIRST_EVENT)).Combinations.Count);
    }

    [Fact]
    public async Task Up_WhenFeiIdsDiffer_ShouldOnlyMergeTheSameFeiId()
    {
        await SeedHorse(11, "Karina", feiId: "105AB12");
        await SeedHorse(12, "Karina", feiId: "105AB12");
        await SeedHorse(13, "Karina", feiId: "106CD34");
        await SeedHorse(14, "Karina");

        await Migrate();

        Assert.Equal([11, 13, 14], await Ids("horses"));
    }

    [Fact]
    public async Task Up_WhenCountriesDiffer_ShouldKeepBoth()
    {
        await SeedAthlete(1, "Ivan Petrov");
        await SeedAthlete(2, "Ivan Petrov", country: ROMANIA);

        await Migrate();

        Assert.Equal([1, 2], await Ids("athletes"));
    }

    [Fact]
    public async Task Up_WhenAParticipationHasNoStoredRecord_ShouldPointItToTheOneWithItsName()
    {
        await SeedAthlete(9, "Ivan Petrov");
        await SeedParticipation(FIRST_EVENT, 1, athleteId: 1, "Ivan Petrov", horseId: 11, "Karina");
        await SeedParticipation(SECOND_EVENT, 1, athleteId: 2, "Ivan Petrov", horseId: 12, "Diana");

        await Migrate();

        Assert.Equal(9, (await ReadCombination(FIRST_EVENT, 1)).Athlete.Id);
        Assert.Equal(9, (await ReadCombination(SECOND_EVENT, 1)).Athlete.Id);
    }

    [Fact]
    public async Task Up_WhenOldCopiesHaveNoCountryId_ShouldCompareTheirCodes()
    {
        await Insert("countries", CountryModel.From(BULGARIA).ToBsonDocument());
        await SeedAthlete(9, "Ivan Petrov");
        await SeedAthlete(8, "Maria Petrova");
        var bulgaria = new BsonDocument
        {
            { "_id", 0 },
            { "Name", "Bulgaria" },
            { "IsoCode", "BUL" },
        };
        var greece = new BsonDocument
        {
            { "_id", 0 },
            { "Name", "Greece" },
            { "IsoCode", "GRC" },
        };
        await SeedParticipation(FIRST_EVENT, 1, 1, "Ivan Petrov", 11, "Karina", x => x["Country"] = bulgaria);
        await SeedParticipation(FIRST_EVENT, 2, 2, "Maria Petrova", 12, "Diana", x => x["Country"] = greece);

        await Migrate();

        Assert.Equal(9, (await ReadCombination(FIRST_EVENT, 1)).Athlete.Id);
        Assert.Equal(2, (await ReadCombination(FIRST_EVENT, 2)).Athlete.Id);
    }

    [Fact]
    public async Task Up_WhenDifferentAthletesShareAnIdWithoutARecord_ShouldMatchEachByName()
    {
        await SeedAthlete(8, "Maria Petrova");
        await SeedAthlete(9, "Ivan Petrov");
        await SeedParticipation(FIRST_EVENT, 1, athleteId: 0, "Ivan Petrov", horseId: 11, "Karina");
        await SeedParticipation(FIRST_EVENT, 2, athleteId: 0, "Maria Petrova", horseId: 12, "Diana");
        await SeedParticipation(FIRST_EVENT, 3, athleteId: 0, "Someone Else", horseId: 13, "Bella");

        await Migrate();

        Assert.Equal(9, (await ReadCombination(FIRST_EVENT, 1)).Athlete.Id);
        Assert.Equal(8, (await ReadCombination(FIRST_EVENT, 2)).Athlete.Id);
        Assert.Equal(0, (await ReadCombination(FIRST_EVENT, 3)).Athlete.Id);
    }

    [Fact]
    public async Task Up_WhenAnEventUsedTheEnglishName_ShouldMatchItAndTakeItsFeiId()
    {
        await SeedAthlete(9, "Иван Петров", nameEnglish: "Ivan Petrov");
        await SeedParticipation(FIRST_EVENT, 1, 1, "Ivan PETROV", 11, "Karina", x => x["FeiId"] = "10012345");

        await Migrate();

        Assert.Equal(9, (await ReadCombination(FIRST_EVENT, 1)).Athlete.Id);
        var athlete = await _database.GetCollection<AthleteModel>("athletes").Find(x => true).SingleAsync();
        Assert.Equal("10012345", athlete.FeiId);
    }

    [Fact]
    public async Task Up_WhenNamesMatchInAStartedEvent_ShouldMergeTheAthletesButNotTheHorses()
    {
        await SeedAthlete(9, "Ivan Petrov");
        await SeedParticipation(FIRST_EVENT, 1, athleteId: 1, "Ivan Petrov", horseId: 11, "Karina");
        await SeedParticipation(FIRST_EVENT, 2, athleteId: 2, "Ivan Petrov", horseId: 12, "Karina");

        await Migrate();

        var first = await ReadCombination(FIRST_EVENT, 1);
        var second = await ReadCombination(FIRST_EVENT, 2);
        Assert.Equal((9, 11), (first.Athlete.Id, first.Horse.Id));
        Assert.Equal((9, 12), (second.Athlete.Id, second.Horse.Id));
    }

    [Fact]
    public async Task Up_WhenAnAthletesCountryHasNoVersion_ShouldStampItSoTheAthleteLoads()
    {
        var document = AthleteModel.From(new Athlete("Ivan Petrov", null, null, BULGARIA, null, 1)).ToBsonDocument();
        document["Country"].AsBsonDocument.Remove("DomainVersion");
        await Insert("athletes", document);

        await Migrate();

        var athlete = await _database.GetCollection<AthleteModel>("athletes").Find(x => true).SingleAsync();
        Assert.Equal("Bulgaria", athlete.MapToEntity().Country.Name);
    }

    [Fact]
    public async Task Up_WhenTheTestEventWasNeverStarted_ShouldDeleteItAndMergeItsAthletes()
    {
        await SeedAthlete(1, "Ivan Petrov");
        await SeedSetup(TEST_EVENT, (3, 1, "Ivan Petrov", 11, "Karina"), (6, 2, "Ivan Petrov", 12, "Diana"));
        await RenameSetup(TEST_EVENT, "Тест");
        await SeedParticipation(FIRST_EVENT, 1, athleteId: 2, "Ivan Petrov", horseId: 12, "Diana");

        await Migrate();

        Assert.Empty(await Ids("configure_events"));
        Assert.Equal([1], await Ids("athletes"));
        Assert.Equal(1, (await ReadCombination(FIRST_EVENT, 1)).Athlete.Id);
    }

    [Fact]
    public async Task Up_WhenAnotherEventHasTheTestEventsId_ShouldKeepIt()
    {
        await SeedSetup(TEST_EVENT, (1, 1, "Ivan Petrov", 11, "Karina"));

        await Migrate();

        Assert.Equal([TEST_EVENT], await Ids("configure_events"));
    }

    [Fact]
    public async Task Up_WhenTheTestEventWasStarted_ShouldKeepIt()
    {
        await SeedSetup(TEST_EVENT, (1, 1, "Ivan Petrov", 11, "Karina"));
        await RenameSetup(TEST_EVENT, "Тест");
        await SeedParticipation(TEST_EVENT, 1, athleteId: 1, "Ivan Petrov", horseId: 11, "Karina", id: 1);

        await Migrate();

        Assert.Equal([TEST_EVENT], await Ids("configure_events"));
    }

    [Fact]
    public async Task Up_WhenACopyHasTheMistypedFeiId_ShouldCorrectAndMergeIt()
    {
        await SeedAthlete(1017609938, "Ivan Petrov", feiId: "10012345");
        await SeedParticipation(FIRST_EVENT, 1, 1444824594, "Ivan Petrov", 11, "Karina", x => x["FeiId"] = "10012335");

        await Migrate();

        var athlete = (await ReadCombination(FIRST_EVENT, 1)).Athlete;
        Assert.Equal((1017609938, "10012345"), (athlete.Id, athlete.FeiId));
    }

    [Fact]
    public async Task Up_WhenTheAthleteHasTheWrongCountry_ShouldCorrectItAndMergeTheCopies()
    {
        await Insert("countries", CountryModel.From(ROMANIA).ToBsonDocument());
        await SeedAthlete(110426193, "Maria Petrova");
        var romania = new BsonDocument
        {
            { "_id", 0 },
            { "Name", "Romania" },
            { "IsoCode", "ROU" },
        };
        await SeedParticipation(FIRST_EVENT, 1, 110426193, "Maria Petrova", 11, "Karina");
        await SeedParticipation(SECOND_EVENT, 1, 0, "Maria Petrova", 11, "Karina", x => x["Country"] = romania);

        await Migrate();

        var athlete = await _database.GetCollection<AthleteModel>("athletes").Find(x => true).SingleAsync();
        Assert.Equal("Romania", athlete.MapToEntity().Country.Name);
        Assert.Equal("Romania", (await ReadCombination(FIRST_EVENT, 1)).Athlete.Country.Name);
        Assert.Equal(110426193, (await ReadCombination(SECOND_EVENT, 1)).Athlete.Id);
    }

    [Fact]
    public async Task Up_WhenAnEventIsLive_ShouldStopWithoutWriting()
    {
        await MigrateAllButThis();
        await SeedAthlete(1, "Ivan Petrov");
        await SeedAthlete(2, "Ivan Petrov");
        await Insert(
            "event_informations",
            new BsonDocument
            {
                { "_id", FIRST_EVENT },
                { "IsActive", true },
                { "EndDay", DateTime.UtcNow.AddDays(1) },
            }
        );

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate());

        Assert.Contains($"Event {FIRST_EVENT} is live", exception.Message);
        Assert.Equal([1, 2], await Ids("athletes"));
    }

    [Fact]
    public async Task Up_WhenDryRun_ShouldListDuplicatesWithoutWriting()
    {
        await MigrateAllButThis();
        await SeedAthlete(1, "Ivan Petrov");
        await SeedAthlete(2, "Ivan Petrov");
        await SeedHorse(11, "Karina", feiId: "105AB12");
        await SeedHorse(12, "Karina", feiId: "106CD34");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Migrate(isDryRun: true));

        Assert.Contains("merge athletes: keep 1 \"Ivan Petrov\"", exception.Message);
        Assert.Contains("different FEI ids", exception.Message);
        Assert.Equal([1, 2], await Ids("athletes"));
    }

    Task Migrate(bool isDryRun = false)
    {
        return MigrateMongo.UpAsync(_paths, _mongo.GetConnectionString(), isDryRun);
    }

    // A dry run and the live event check would otherwise stop at an older migration.
    async Task MigrateAllButThis()
    {
        await Migrate();
        await _database
            .GetCollection<BsonDocument>("changelog")
            .DeleteOneAsync(new BsonDocument("fileName", MIGRATION));
    }

    Task SeedAthlete(int id, string name, string? feiId = null, string? nameEnglish = null, Country? country = null)
    {
        var athlete = new Athlete(name, nameEnglish, feiId, country ?? BULGARIA, null, id);
        return Insert("athletes", AthleteModel.From(athlete).ToBsonDocument());
    }

    Task SeedHorse(int id, string name, string? feiId = null)
    {
        return Insert("horses", HorseModel.From(new Horse(name, null, feiId, id)).ToBsonDocument());
    }

    Task SeedParticipation(
        int eventId,
        int number,
        int athleteId,
        string athlete,
        int horseId,
        string horse,
        Action<BsonDocument>? changeAthlete = null,
        int? id = null
    )
    {
        var participation = IntegrationPayloadFactory.ActiveParticipation(
            eventId,
            number,
            id: id ?? eventId * 10 + number,
            startTime: new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.Zero)
        );
        var document = ParticipationModel.MapFrom(participation).ToBsonDocument();
        document["Combination"]["Athlete"]["_id"] = athleteId;
        document["Combination"]["Athlete"]["Name"] = athlete;
        changeAthlete?.Invoke(document["Combination"]["Athlete"].AsBsonDocument);
        document["Combination"]["Horse"]["_id"] = horseId;
        document["Combination"]["Horse"]["Name"] = horse;
        return Insert("event_participations", document);
    }

    Task SeedSetup(int eventId, params (int Number, int AthleteId, string Athlete, int HorseId, string Horse)[] starts)
    {
        var combinations = starts
            .Select(x => new Setup.Combination(
                x.Number,
                new Athlete(x.Athlete, null, null, BULGARIA, null, x.AthleteId),
                new Horse(x.Horse, null, null, x.HorseId),
                x.Number + 300
            ))
            .ToList();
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
            combinations.Select(x => new Setup.Participation(
                false,
                x,
                ParticipationCategory.Senior,
                null,
                null,
                x.Number + 500
            )),
            6
        );
        var configured = new ConfigureEvent(
            "Event",
            "Location",
            BULGARIA,
            null,
            [competition],
            [],
            [loop],
            combinations,
            eventId
        );
        return Insert("configure_events", ConfigureEventModel.From(configured).ToBsonDocument());
    }

    Task Insert(string collection, BsonDocument document)
    {
        return _database.GetCollection<BsonDocument>(collection).InsertOneAsync(document);
    }

    Task RenameSetup(int eventId, string name)
    {
        return _database
            .GetCollection<BsonDocument>("configure_events")
            .UpdateOneAsync(new BsonDocument("_id", eventId), new BsonDocument("$set", new BsonDocument("Name", name)));
    }

    async Task<int[]> Ids(string collection)
    {
        var documents = await _database.GetCollection<BsonDocument>(collection).Find(new BsonDocument()).ToListAsync();
        return documents.Select(x => x["_id"].AsInt32).Order().ToArray();
    }

    // Loading it as the app does also runs the checks that refuse the same athlete or horse twice.
    async Task<ConfigureEvent> ReadSetup(int eventId)
    {
        var stored = await _database
            .GetCollection<ConfigureEventModel>("configure_events")
            .Find(x => x.Id == eventId)
            .SingleAsync();
        return stored.MapToEntity();
    }

    async Task<CombinationModel> ReadCombination(int eventId, int number)
    {
        var participation = await _database
            .GetCollection<ParticipationModel>("event_participations")
            .Find(x => x.Id == eventId * 10 + number)
            .SingleAsync();
        return participation.Combination;
    }
}
