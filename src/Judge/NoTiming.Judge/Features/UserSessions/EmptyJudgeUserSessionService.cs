using NC.Injection;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Judge.Features.UserSessions;

internal class EmptyJudgeUserSessionService : IUiUserSession, IScoped
{
    public Task DeleteCurrent()
    {
        return Task.CompletedTask;
    }

    public Task<NoTimingUserSessionStateModel?> GetCurrent()
    {
        return Task.FromResult<NoTimingUserSessionStateModel?>(null);
    }

    public Task SetEventId(int? eventId)
    {
        return Task.CompletedTask;
    }
}
