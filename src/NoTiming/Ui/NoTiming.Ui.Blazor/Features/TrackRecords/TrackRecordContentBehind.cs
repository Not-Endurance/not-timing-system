using MudBlazor;
using NC.Blazor.Components.Abstractions;
using NC.Blazor.Components.Print;
using NC.Print;
using NoTiming.Application.Contracts.Pdf;
using NoTiming.Blazor.Components.Print;
using NoTiming.Domain.Core.Objects.TrackRecords;
using NoTiming.Ui.Contracts.Features.TrackRecords;

namespace NoTiming.Ui.Blazor.Features.TrackRecords;

public class TrackRecordContentBehind : NComponent
{
    const decimal DEFAULT_PRINT_SCALE = 0.85m;
    const string BACKDROP_IMAGE = "appicon.svg";

    readonly HashSet<int> _openRides = [];
    IReadOnlyList<TrackRecordSubject> _subjects = [];

    [Inject]
    ITrackRecordService Service { get; set; } = default!;

    [Inject]
    INoTimingPrintRequestFactory PrintRequests { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsEmpty => !IsLoading && Record == null;
    protected TrackRecordKind Kind { get; private set; } = TrackRecordKind.Athlete;
    protected TrackRecordSubject? Subject { get; private set; }
    protected TrackRecord? Record { get; private set; }
    protected IReadOnlySet<int> OpenRides => _openRides;
    protected bool IsEveryRideOpen => Record != null && _openRides.Count == Record.Entries.Count;
    protected decimal PrintFontScale { get; set; } = DEFAULT_PRINT_SCALE;
    protected IReadOnlyList<NPrintPanelAction> PrintActions =>
        [
            NPrintPanelAction.PrintPdf(
                NC.Localization.NStrings.Print_string,
                CreatePrintRequest,
                Icons.Material.Outlined.Print
            ),
        ];

    protected override async Task OnInitializedAsync()
    {
        await LoadSubjects();
    }

    protected async Task SelectKindSafe(TrackRecordKind kind)
    {
        if (kind == Kind)
        {
            return;
        }

        Kind = kind;
        Clear();
        await LoadSubjects();
    }

    protected Task<IEnumerable<TrackRecordSubject?>> SearchSafe(string? term, CancellationToken _)
    {
        var found = string.IsNullOrWhiteSpace(term) ? _subjects : _subjects.Where(x => x.Matches(term));
        return Task.FromResult<IEnumerable<TrackRecordSubject?>>(found);
    }

    protected async Task SelectSubjectSafe(TrackRecordSubject? subject)
    {
        Clear();
        Subject = subject;
        if (subject == null)
        {
            return;
        }

        try
        {
            IsLoading = true;
            var record = await Service.Read(subject);
            // Another one can be selected while this one loads.
            if (Subject == subject)
            {
                Record = record;
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
        finally
        {
            IsLoading = Subject != subject && IsLoading;
        }
    }

    protected void ToggleEveryRideSafe(bool isOpen)
    {
        _openRides.Clear();
        if (isOpen && Record != null)
        {
            _openRides.UnionWith(Record.Entries.Select(x => x.Participation.Id));
        }
    }

    protected void ToggleRideSafe(int participationId)
    {
        if (!_openRides.Remove(participationId))
        {
            _openRides.Add(participationId);
        }
    }

    async Task LoadSubjects()
    {
        var kind = Kind;
        try
        {
            IsLoading = true;
            _subjects = [];
            var subjects = await Service.ReadSubjects(kind);
            // The kind can be switched again while the list loads.
            if (Kind == kind)
            {
                _subjects = subjects;
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
        finally
        {
            IsLoading = Kind != kind && IsLoading;
        }
    }

    void Clear()
    {
        Subject = null;
        Record = null;
        _openRides.Clear();
    }

    Task<NPrintDocumentRequest> CreatePrintRequest(NPrintPanelContext context)
    {
        if (Record == null)
        {
            throw new InvalidOperationException("There is no track record to print.");
        }

        return PrintRequests.CreateTrackRecord(
            Record,
            OpenRides,
            context,
            PdfFileNameHelper.TrackRecordPdf(Record.Subject.GetDisplayName()),
            BACKDROP_IMAGE
        );
    }
}
