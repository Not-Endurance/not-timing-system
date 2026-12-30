using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NC.Server.Authentication;
using NoTiming.Api.Application.Features.ManageUserRoles;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;

namespace NoTiming.Api.Controllers;

/// <summary>Who holds which user role. A person gives and takes away only the roles below their own.</summary>
[Authorize(Policy = AccessPolicies.MANAGE_USER_ROLES)]
public class UserRoleController : ApiControllerBase
{
    readonly UserRoleService _service;

    public UserRoleController(
        IFunctionLogger<UserRoleController> logger,
        UserRoleService service,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _service = service;
    }

    [HttpGet("user-roles")]
    public async Task<IActionResult> ReadHolders()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadHolders));
        TagRequest(request);
        LogInformation(request, nameof(ReadHolders));

        return Ok(await _service.ReadHolders(HttpContext.RequestAborted));
    }

    [HttpGet("user-roles/search")]
    public async Task<IActionResult> Search([FromQuery] string? email)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Search));
        TagRequest(request);
        LogInformation(request, nameof(Search));

        return Ok(await _service.Search(email, HttpContext.RequestAborted));
    }

    [HttpPatch("user-roles/{userId:int}")]
    public async Task<IActionResult> Assign(int userId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Assign));
        TagRequest(request);
        LogInformation(request, nameof(Assign));

        var payload = await ReadBody<UserRoleChangeModel>(request);
        var outcome = await _service.Assign(User, userId, payload.Role, HttpContext.RequestAborted);
        return outcome switch
        {
            UserRoleChangeOutcome.Changed => Ok(),
            UserRoleChangeOutcome.Refused => Forbidden(),
            UserRoleChangeOutcome.UserNotFound => NotFound(),
            _ => Conflict(),
        };
    }
}
