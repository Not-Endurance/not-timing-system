using NoTiming.Application.Contracts.Watcher.Models;

namespace NoTiming.Application.UserSession;

/// <summary>What the signed-in person keeps for the current event.</summary>
public interface IUiUserSession
{
    /// <summary>Null when nobody is signed in or no event is selected. Empty when the person kept nothing yet.</summary>
    Task<NoTimingUserSessionStateModel?> GetCurrent();
    Task SetEventId(int? eventId);
    Task Watch(int participationId);
    Task Unwatch(int participationId);
    Task DeleteCurrent();
}
