using Microsoft.AspNetCore.Components.Authorization;
using NC.Application.Authentication.User;
using NC.Injection;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Ui.Application.Features.Sessions;

public class UiUserSessionService : IUiUserSession, IScoped
{
    readonly AuthenticationStateProvider _authentication;
    readonly INoTimingUserSessionRepository _userSessions;
    int? _eventId;

    public UiUserSessionService(
        AuthenticationStateProvider authentication,
        INoTimingUserSessionRepository userSessions
    )
    {
        _authentication = authentication;
        _userSessions = userSessions;
    }

    public async Task<NoTimingUserSessionStateModel?> GetCurrent()
    {
        if (_eventId is not { } eventId || await ResolveUser() is not { } userIdentifier)
        {
            return null;
        }

        var session = await _userSessions.ReadByUserIdentifier(userIdentifier, eventId);
        return session?.State?.Copy() ?? new NoTimingUserSessionStateModel();
    }

    public Task SetEventId(int? eventId)
    {
        _eventId = eventId ?? _eventId;
        return Task.CompletedTask;
    }

    public async Task Watch(int participationId)
    {
        if (_eventId is { } eventId && await ResolveUser() is { } userIdentifier)
        {
            await _userSessions.Watch(userIdentifier, eventId, participationId);
        }
    }

    public async Task Unwatch(int participationId)
    {
        if (_eventId is { } eventId && await ResolveUser() is { } userIdentifier)
        {
            await _userSessions.Unwatch(userIdentifier, eventId, participationId);
        }
    }

    public async Task DeleteCurrent()
    {
        if (_eventId is not { } eventId || await ResolveUser() is not { } userIdentifier)
        {
            return;
        }

        var currentSession = await _userSessions.ReadByUserIdentifier(userIdentifier, eventId);
        if (currentSession == null)
        {
            return;
        }

        await _userSessions.Delete(currentSession);
    }

    async Task<string?> ResolveUser()
    {
        var user = (await _authentication.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true ? NUserClaimsHelper.ResolveUserIdentifier(user) : null;
    }
}
