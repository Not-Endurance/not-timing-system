using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using NoTiming.Api.Application.Features.Access;

namespace NoTiming.Api.Access;

/// <summary>
/// Admits the user when they may operate the event that the request names. A request that names no event is refused, so the
/// policy on a route without an event id closes the route rather than opening it.
/// </summary>
internal sealed class OperateEventHandler : AuthorizationHandler<OperateEventRequirement>
{
    readonly IEventAccess _access;

    public OperateEventHandler(IEventAccess access)
    {
        _access = access;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperateEventRequirement requirement
    )
    {
        if (
            context.Resource is HttpContext http
            && http.Request.ReadEventId() is { } eventId
            && await _access.CanOperate(context.User, eventId)
        )
        {
            context.Succeed(requirement);
        }
    }
}
