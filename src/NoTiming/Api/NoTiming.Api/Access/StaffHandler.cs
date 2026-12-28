using Microsoft.AspNetCore.Authorization;
using NoTiming.Api.Application.Features.Access;

namespace NoTiming.Api.Access;

internal sealed class StaffHandler : AuthorizationHandler<StaffRequirement>
{
    readonly IEventAccess _access;

    public StaffHandler(IEventAccess access)
    {
        _access = access;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        StaffRequirement requirement
    )
    {
        if (await _access.IsStaff(context.User))
        {
            context.Succeed(requirement);
        }
    }
}
