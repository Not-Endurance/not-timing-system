using NoTiming.Application.Contracts.Watcher.Models;

namespace NoTiming.Application.UserSession;

public interface IUiUserSession
{
    Task<NoTimingUserSessionStateModel?> GetCurrent();
    Task SetEventId(int? eventId);
    Task DeleteCurrent();
}
