using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using NC.Application.RPC;
using NoTiming.Api.Application.Features.Access;

namespace NoTiming.Api.Access;

/// <summary>
/// Admits the user when they may operate the event that the request names. A request that names no event is refused, so the
/// policy on a route without an event id closes the route rather than opening it.
/// </summary>
internal sealed class OperateEventHandler : AuthorizationHandler<OperateEventRequirement>
{
    const string EVENT_ID = "eventId";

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
            && ReadEventId(http.Request) is { } eventId
            && await _access.CanOperate(context.User, eventId)
        )
        {
            context.Succeed(requirement);
        }
    }

    static int? ReadEventId(HttpRequest request)
    {
        // The route wins, so a query value can't stand in for the event that a route acts on.
        var value = request.RouteValues.TryGetValue(EVENT_ID, out var route)
            ? route?.ToString()
            : request.Query[RpcConstants.CONNECTION_GROUP_KEY].ToString();
        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }
}
