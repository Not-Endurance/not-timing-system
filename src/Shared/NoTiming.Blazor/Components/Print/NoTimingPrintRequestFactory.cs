using System.Text;
using NC.Blazor.Components.Print;
using NC.Injection;
using NC.Print;
using NoTiming.Application.Contracts;
using NoTiming.Application.Contracts.Pdf;
using NoTiming.Blazor.Components.Results;
using NoTiming.Blazor.Components.TrackRecords;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Objects.Documents;
using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Blazor.Components.Print;

public sealed class NoTimingPrintRequestFactory : INoTimingPrintRequestFactory, ITransient
{
    const string HANDOUT_PAGE_MARGIN = "6mm 6mm 10mm 6mm";
    const string LIST_PAGE_MARGIN = "10mm 10mm 12mm 10mm";

    readonly INHtmlComponentRenderer _renderer;

    public NoTimingPrintRequestFactory(INHtmlComponentRenderer renderer)
    {
        _renderer = renderer;
    }

    static string GeneratedByText => $"{Generated_by_NoTiming_System_v_string}{ApplicationConstants.VERSION}";

    public async Task<NPrintDocumentRequest> CreateHandouts(
        IReadOnlyList<ResultsDocument> documents,
        NPrintPanelContext context,
        string fileName
    )
    {
        var html = await RenderResults(documents, LogoConstants.Fei, LogoConstants.Bfks);

        return new NPrintDocumentRequest
        {
            Title = Handouts_string,
            FileName = EnsureExtension(fileName, ".pdf"),
            Html = html,
            FooterText = GeneratedByText,
            BackdropImage = LogoConstants.NoTiming,
            Page = new NPrintPageOptions
            {
                PaperFormat = context.PaperFormat,
                Orientation = context.Orientation,
                Scale = context.Scale,
                Margin = HANDOUT_PAGE_MARGIN,
            },
        };
    }

    public async Task<NPrintDocumentRequest> CreateRanklist(
        ResultsDocument document,
        NPrintPanelContext context,
        string fileName,
        string? leftLogo,
        string? rightLogo,
        bool renderVetData = false
    )
    {
        var html = await RenderResult(document, leftLogo, rightLogo, renderVetData);
        return CreateListRequest(Ranklist_string, fileName, html, context, LogoConstants.NoTiming);
    }

    public async Task<NPrintDocumentRequest> CreateTrackRecord(
        TrackRecord record,
        IReadOnlySet<int> openRides,
        NPrintPanelContext context,
        string fileName,
        string backdropImage
    )
    {
        var html = await _renderer.Render<TrackRecordComponent>(
            new Dictionary<string, object?>
            {
                [nameof(TrackRecordComponent.Record)] = record,
                [nameof(TrackRecordComponent.OpenRides)] = openRides,
            }
        );
        return CreateListRequest(Track_record_string, fileName, html, context, backdropImage);
    }

    async Task<string> RenderResult(
        ResultsDocument document,
        string? leftLogo,
        string? rightLogo,
        bool renderVetData
    )
    {
        return await _renderer.Render<ResultComponent>(
            new Dictionary<string, object?>
            {
                [nameof(ResultComponent.Document)] = document,
                [nameof(ResultComponent.LeftLogo)] = leftLogo,
                [nameof(ResultComponent.RightLogo)] = rightLogo,
                [nameof(ResultComponent.RenderVetData)] = renderVetData,
            }
        );
    }

    async Task<string> RenderResults(IReadOnlyList<ResultsDocument> documents, string? leftLogo, string? rightLogo)
    {
        var html = new StringBuilder();
        foreach (var document in documents)
        {
            if (html.Length > 0)
            {
                html.AppendLine();
            }

            html.Append(await RenderResult(document, leftLogo, rightLogo, renderVetData: false));
        }

        return html.ToString();
    }

    static NPrintDocumentRequest CreateListRequest(
        string title,
        string fileName,
        string html,
        NPrintPanelContext context,
        string backdropImage
    )
    {
        return new NPrintDocumentRequest
        {
            Title = title,
            FileName = EnsureExtension(fileName, ".pdf"),
            Html = html,
            FooterText = GeneratedByText,
            BackdropImage = backdropImage,
            Page = new NPrintPageOptions
            {
                PaperFormat = NPrintPaperFormat.A4,
                Orientation = NPrintOrientation.Portrait,
                Scale = context.Scale,
                Margin = LIST_PAGE_MARGIN,
            },
        };
    }

    static string EnsureExtension(string fileName, string extension)
    {
        return fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? fileName : $"{fileName}{extension}";
    }
}

public interface INoTimingPrintRequestFactory
{
    Task<NPrintDocumentRequest> CreateHandouts(
        IReadOnlyList<ResultsDocument> documents,
        NPrintPanelContext context,
        string fileName
    );

    /// <param name="renderVetData">Whether to print the vet's findings below the times of each participation.</param>
    Task<NPrintDocumentRequest> CreateRanklist(
        ResultsDocument document,
        NPrintPanelContext context,
        string fileName,
        string? leftLogo,
        string? rightLogo,
        bool renderVetData = false
    );

    /// <param name="openRides">The ids of the participations printed with their phases.</param>
    /// <param name="backdropImage">The path of the logo behind the page, in the app that prints.</param>
    Task<NPrintDocumentRequest> CreateTrackRecord(
        TrackRecord record,
        IReadOnlySet<int> openRides,
        NPrintPanelContext context,
        string fileName,
        string backdropImage
    );
}
