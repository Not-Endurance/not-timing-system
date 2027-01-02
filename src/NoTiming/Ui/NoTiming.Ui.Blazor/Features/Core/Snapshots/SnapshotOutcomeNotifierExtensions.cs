using NC.Notify;
using NoTiming.Application.Contracts.Core;

namespace NoTiming.Ui.Blazor.Features.Core.Snapshots;

internal static class SnapshotOutcomeNotifierExtensions
{
    /// <summary>Says that every time was recorded, or how many were and which were not.</summary>
    public static void ShowOutcome(
        this INotifier notifier,
        IReadOnlyList<SnapshotEntryOutcome> outcomes,
        string snapshotType,
        Func<SnapshotEntryOutcome, string> describeRefused
    )
    {
        var refused = outcomes.Where(x => x.IsRefused).ToList();
        if (refused.Count == 0)
        {
            notifier.Success(string.Format(Snapshots_sent_as__string, snapshotType));
            return;
        }

        notifier.Warn(
            string.Format(
                __recorded_Not_recorded___string,
                outcomes.Count - refused.Count,
                string.Join(", ", refused.Select(describeRefused))
            )
        );
    }
}
