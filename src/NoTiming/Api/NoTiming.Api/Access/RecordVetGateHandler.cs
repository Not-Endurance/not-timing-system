using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using NoTiming.Api.Application.Features.Access;

namespace NoTiming.Api.Access;

/// <summary>
/// Admits the user when they may record vet-gate exams in the event that the request names. A request that names no event
/// is refused, as <see cref="OperateEventHandler"/> refuses it.
/// </summary>
internal sealed class RecordVetGateHandler : AuthorizationHandler<RecordVetGateRequirement>
{
    readonly IEventAccess _access;

    public RecordVetGateHandler(IEventAccess access)
    {
        _access = access;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RecordVetGateRequirement requirement
    )
    {
        if (
            context.Resource is HttpContext http
            && http.Request.ReadEventId() is { } eventId
            && await _access.CanRecordVetGate(context.User, eventId)
        )
        {
            context.Succeed(requirement);
        }
    }
}
