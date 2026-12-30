using System.Security.Claims;
using NoTiming.Domain.Setup.Aggregates;

namespace NoTiming.Application.Contracts.Access;

/// <summary>
/// Whether a page offers a person the actions on an event setup: starting, editing and resetting. It only decides what to
/// show. The server decides for itself on every request.
/// </summary>
public static class ConfigureEventAccess
{
    public static bool CanOperate(ClaimsPrincipal user, ConfigureEvent configureEvent)
    {
        return UserRoleHierarchy.HasAtLeast(user, UserRoles.MANAGER)
            || configureEvent.Operators.Any(x => user.HasClaim(ClaimTypes.NameIdentifier, x.User.Id.ToString()));
    }
}
