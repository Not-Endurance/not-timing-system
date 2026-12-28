using System.Security.Claims;

namespace NoTiming.Api.Application.Features.Access;

/// <summary>Decides who may run an event: a manager runs any event, and an operator runs the events they are listed on.</summary>
public interface IEventAccess
{
    Task<bool> CanRun(ClaimsPrincipal user, int eventId);

    /// <summary>Whether the user is a manager or an operator of at least one event.</summary>
    Task<bool> IsStaff(ClaimsPrincipal user);
}
