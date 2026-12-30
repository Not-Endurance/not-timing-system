using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NC.Server.Authentication.Interface;
using NoTiming.Api.Application.Account;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Account;

namespace NoTiming.Api.Controllers;

/// <summary>
/// The directory of users, which Judge searches. It answers only a manager or an operator, because it holds the
/// addresses of everyone who registered. A person's own profile is read and changed through the session routes, not here.
/// </summary>
[Authorize(Policy = AccessPolicies.STAFF)]
public class UserController : ApiControllerBase
{
    readonly IUserRepository _users;

    public UserController(
        IFunctionLogger<UserController> logger,
        IUserRepository users,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _users = users;
    }

    [HttpGet("users")]
    public async Task<IActionResult> ReadMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadMany));
        TagRequest(request);
        LogInformation(request, nameof(ReadMany));

        var users = await _users.ReadMany<NoTimingProfile>(HttpContext.RequestAborted);
        return Ok(users.Select(UserModels.From).ToArray());
    }
}
