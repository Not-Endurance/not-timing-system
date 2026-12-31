using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NC.Blazor;
using NC.Blazor.Components.Print;
using NC.Krud.Blazor;
using NC.Print;
using NoTiming.Blazor.Components.Print;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Objects;
using NoTiming.Domain.Core.Objects.Documents;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using static NoTiming.Shared.Localization.NoTimingStrings;

namespace NoTiming.Blazor.Tests.Components.Print;

public sealed class NoTimingPrintRequestFactoryTests : IAsyncDisposable
{
    static readonly NPrintPanelContext PRINT_CONTEXT = new(1m, NPrintPaperFormat.A4, NPrintOrientation.Portrait);

    readonly ServiceProvider _services;
    readonly NoTimingPrintRequestFactory _factory;

    public NoTimingPrintRequestFactoryTests()
    {
        _services = new ServiceCollection()
            .AddLogging()
            .AddNBlazor(new ConfigurationBuilder().Build())
            .AddTransient(typeof(KrudDialogService<,>))
            .AddSingleton<IJSRuntime, NoBrowser>()
            .BuildServiceProvider();
        _factory = new NoTimingPrintRequestFactory(
            new NHtmlComponentRenderer(
                _services.GetRequiredService<IServiceScopeFactory>(),
                _services.GetRequiredService<ILoggerFactory>()
            )
        );
    }

    [Fact]
    public async Task CreateRanklist_WhenVetDataIsRendered_ShouldAddATableWithTheFindingsAcrossAndTheGatesDown()
    {
        var document = Document(new VetGateExam(heartRate: 58, gait: VetGateScore.A), new VetGateExam(heartRate: 61));

        var tables = await PrintRanklist(document, renderVetData: true);

        Assert.Equal(2, tables.Count);
        Assert.Equal(
            [
                ["", Heart_rate_short_string, Gait_string],
                ["GATE1/40", "58", "A"],
                ["GATE2/70", "61", "-"],
            ],
            Read(tables[1])
        );
    }

    [Fact]
    public async Task CreateRanklist_WhenThereAreRemarksAndInitials_ShouldLeaveThemOut()
    {
        var document = Document(new VetGateExam(heartRate: 58, remarks: "Girth gall", vetInitials: "AB"));

        var tables = await PrintRanklist(document, renderVetData: true);

        Assert.Equal(["", Heart_rate_short_string], Read(tables[1])[0]);
    }

    [Fact]
    public async Task CreateRanklist_WhenVetDataIsRendered_ShouldGiveEachAcronymItsFullName()
    {
        var tables = await PrintRanklist(Document(new VetGateExam(heartRate: 58)), renderVetData: true);

        Assert.Equal(Heart_rate_string, tables[1].QuerySelector("abbr")?.GetAttribute("title"));
    }

    [Fact]
    public async Task CreateRanklist_WhenVetDataIsRendered_ShouldKeepTheTimesAsTheyAre()
    {
        var document = Document(new VetGateExam(heartRate: 58));

        var with = await PrintRanklist(document, renderVetData: true);
        var without = await PrintRanklist(document, renderVetData: false);

        Assert.Equal(Read(without[0]), Read(with[0]));
    }

    [Fact]
    public async Task CreateRanklist_WhenVetDataIsNotRendered_ShouldPrintOnlyTheTimes()
    {
        var tables = await PrintRanklist(Document(new VetGateExam(heartRate: 58)), renderVetData: false);

        Assert.Single(tables);
    }

    [Fact]
    public async Task CreateRanklist_WhenNothingWasFound_ShouldPrintOnlyTheTimes()
    {
        var tables = await PrintRanklist(Document(), renderVetData: true);

        Assert.Single(tables);
    }

    [Fact]
    public async Task CreateHandouts_WhenThereIsVetData_ShouldPrintOnlyTheTimes()
    {
        var request = await _factory.CreateHandouts(
            [Document(new VetGateExam(heartRate: 58))],
            PRINT_CONTEXT,
            "handouts"
        );

        Assert.Single(FindTables(request));
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
    }

    async Task<IReadOnlyList<IElement>> PrintRanklist(ResultsDocument document, bool renderVetData)
    {
        return FindTables(
            await _factory.CreateRanklist(document, PRINT_CONTEXT, "ranklist", null, null, renderVetData)
        );
    }

    static IReadOnlyList<IElement> FindTables(NPrintDocumentRequest request)
    {
        return new HtmlParser().ParseDocument(request.Html).QuerySelectorAll(".results-entry table").ToArray();
    }

    static string[][] Read(IElement table)
    {
        return table
            .QuerySelectorAll("tr")
            .Select(row => row.QuerySelectorAll("th, td").Select(x => x.TextContent.Trim()).ToArray())
            .ToArray();
    }

    static ResultsDocument Document(VetGateExam? first = null, VetGateExam? second = null)
    {
        var country = new Country(1, "Bulgaria", "BG", "BUL", "bg-BG");
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var participation = new Participation(
            ParticipationCategory.Senior,
            new Competition("CEI", false),
            new Combination(
                12,
                new Athlete("Ivan Petrov", null, country, null, null, 1),
                new Horse("Storm", null, null, 1),
                null,
                "70",
                null,
                1
            ),
            new PhaseCollection(
                [Phase("GATE1/40", 40, new Timestamp(start), first, 1), Phase("GATE2/70", 30, null, second, 2)]
            ),
            null,
            1,
            1
        );
        var ranking = new Ranking(
            "CEI",
            false,
            ParticipationCategory.Senior,
            null,
            null,
            null,
            null,
            null,
            [new RankingEntry(participation, null, false, 1)],
            1,
            1
        );
        var span = new EventSpan(start, start.AddDays(1), "Europe/Sofia");
        return new ResultsDocument(
            new Result(ranking),
            new EventInformation(country, "Event", "Sofia", span, null, 1),
            []
        );
    }

    static Phase Phase(string gate, double length, Timestamp? start, VetGateExam? exam, int id)
    {
        return new Phase(
            gate,
            length,
            40,
            40,
            false,
            null,
            start,
            null,
            null,
            null,
            false,
            false,
            false,
            id,
            vetGate: exam
        );
    }

    sealed class NoBrowser : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            throw new NotSupportedException();
        }

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[]? args
        )
        {
            throw new NotSupportedException();
        }
    }
}
