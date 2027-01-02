using NC.Application.Behinds.Adapters;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Ui.Contracts.Features.Dashboard;

/// <summary>The participations that the signed-in person watches in the current event. It follows their changes.</summary>
public interface IWatchlistService : IStatefulService
{
    /// <summary>False for a visitor who is not signed in.</summary>
    bool CanWatch { get; }

    /// <summary>The watched participations by start number.</summary>
    IReadOnlyList<Participation> Watched { get; }
    bool IsWatched(int participationId);

    /// <summary>Starts or stops watching. The list changes once the server has stored it.</summary>
    Task Toggle(int participationId);
}
