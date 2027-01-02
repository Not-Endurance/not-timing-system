using NC.Blazor.Components.Abstractions;
using NC.Blazor.Components.Buttons;
using NC.Notify;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Watcher;
using NoTiming.Ui.Blazor.Features.Socket;
using NoTiming.Ui.Contracts.Features.Access;
using NoTiming.Ui.Contracts.Features.Snapshots;

namespace NoTiming.Ui.Blazor.Features.Core.Snapshots;

public class SnapshotContentBehind : NStatefulComponent
{
    [Inject]
    INotifier Notifier { get; set; } = default!;

    [Inject]
    ISnapshotService SnapshotService { get; set; } = default!;

    [Inject]
    BlazorSocketService BlazorSocketService { get; set; } = default!;

    [Inject]
    IUiAccessContext AccessState { get; set; } = default!;

    [Inject]
    NavigationManager Navigator { get; set; } = default!;

    protected IReadOnlyList<Participation> Participations => SnapshotService.Participations;
    protected IReadOnlyList<Snapshot> Snapshots => SnapshotService.Snapshots;
    protected IReadOnlyList<NDropdownButtonDescriptor> PublishDescriptors =>
        [
            new(Arrive_string, () => SendHandler(SnapshotType.Arrive)),
            new(Presentation_string, () => SendHandler(SnapshotType.Present)),
        ];
    protected int UnsavedCount => SnapshotService.UnsavedCount;
    protected int CapturedSnapshotsCount => Snapshots.Count(x => x.Timestamp != null);

    protected override async Task OnInitializedAsync()
    {
        await Observe(AccessState);
        await Observe(SnapshotService);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (UiAccessPolicy.ShouldRedirectFromSnapshots(AccessState.AccessLevel))
        {
            Navigator.NavigateTo(UiAccessPolicy.ResolveSnapshotFallbackRoute());
            return;
        }

        if (firstRender)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            await BlazorSocketService.EnsureConnected();
        }
    }

    protected async Task SendHandler(SnapshotType snapshotType)
    {
        try
        {
            var outcomes = await SnapshotService.Publish(snapshotType);
            if (outcomes.Count > 0)
            {
                // The reasons show beside the times, which stay on the page.
                Notifier.ShowOutcome(outcomes, GetSnapshotTypeText(snapshotType), x => $"#{x.Number}");
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }
        finally
        {
            StateHasChanged();
        }
    }

    protected Task MoveToSnapshot(Participation? participation)
    {
        try
        {
            if (participation != null)
            {
                SnapshotService.SelectForSnapshot(participation);
            }
        }
        catch (Exception ex)
        {
            Handle(ex);
        }

        return Task.CompletedTask;
    }

    protected string GetSnapshotTypeText(SnapshotType snapshotType)
    {
        return snapshotType switch
        {
            SnapshotType.Arrive => Arrive_string,
            SnapshotType.Present => Presentation_string,
            _ => snapshotType.ToString(),
        };
    }
}
