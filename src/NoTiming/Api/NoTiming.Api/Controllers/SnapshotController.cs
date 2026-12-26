using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NC.Server.Authentication.Interface;
using NoTiming.Api.Application.Features.Snapshots;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Watcher.Models;

namespace NoTiming.Api.Controllers;

[Authorize]
public class SnapshotController : ApiControllerBase
{
    readonly SnapshotApplicationService _snapshots;

    public SnapshotController(
        IFunctionLogger<SnapshotController> logger,
        ITelemetryService telemetry,
        SnapshotApplicationService snapshots
    )
        : base(logger, telemetry)
    {
        _snapshots = snapshots;
    }

    [HttpPost("snapshots/{eventId:int}")]
    public async Task<IActionResult> Apply(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Apply));
        TagRequest(request);
        LogInformation(request, nameof(Apply));
        var userId = User.GetRequiredSignedInUserId();
        var group = await ReadBody<SnapshotGroupModel>(request);
        var applied = await _snapshots.Apply(userId, eventId, group);
        return Ok(applied);
    }
}
