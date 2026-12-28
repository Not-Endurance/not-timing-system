using System.Security.Claims;
using NC.Server.Authentication.Interface;
using NoTiming.Application.Contracts.Access;

namespace NoTiming.Api.Application.Features.Access;

internal sealed class EventAccess : IEventAccess
{
    readonly IEventOperatorLookup _operators;

    public EventAccess(IEventOperatorLookup operators)
    {
        _operators = operators;
    }

    public async Task<bool> CanRun(ClaimsPrincipal user, int eventId)
    {
        if (user.GetSignedInUserId() is not { } userId)
        {
            return false;
        }

        return IsManager(user) || await _operators.IsOperator(userId, eventId);
    }

    public async Task<bool> IsStaff(ClaimsPrincipal user)
    {
        if (user.GetSignedInUserId() is not { } userId)
        {
            return false;
        }

        return IsManager(user) || await _operators.IsOperatorOfAny(userId);
    }

    static bool IsManager(ClaimsPrincipal user)
    {
        return RoleHierarchy.AtLeast(AccessRoles.MANAGER).Any(user.IsInRole);
    }
}
