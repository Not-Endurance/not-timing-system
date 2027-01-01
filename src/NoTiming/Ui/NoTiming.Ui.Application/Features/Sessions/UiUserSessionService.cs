using NC.Application.Authentication.Abstractions;
using NC.Injection;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Ui.Application.Features.Sessions;

public class UiUserSessionService : IUiUserSession, IScoped
{
    readonly INUserSession _nUserSessionService;
    readonly INoTimingUserSessionRepository _userSessions;
    int? _eventId;

    public UiUserSessionService(INUserSession nUserSessionService, INoTimingUserSessionRepository userSessions)
    {
        _nUserSessionService = nUserSessionService;
        _userSessions = userSessions;
    }

    public async Task<NoTimingUserSessionStateModel?> GetCurrent()
    {
        if (_eventId == null)
        {
            return null;
        }

        var userSession = await _nUserSessionService.GetCurrent<NoTimingUserSessionStateModel>();
        if (userSession == null)
        {
            return null;
        }

        return (await _userSessions.ReadByUserIdentifier(userSession.UserIdentifier, _eventId.Value))?.State?.Copy();
    }

    public Task SetEventId(int? eventId)
    {
        _eventId = eventId ?? _eventId;
        return Task.CompletedTask;
    }

    public async Task DeleteCurrent()
    {
        var userSession = await _nUserSessionService.GetCurrent<NoTimingUserSessionStateModel>();
        if (userSession == null || _eventId == null)
        {
            return;
        }

        var currentSession = await _userSessions.ReadByUserIdentifier(userSession.UserIdentifier, _eventId.Value);
        if (currentSession == null)
        {
            return;
        }

        await _userSessions.Delete(currentSession);
    }
}
