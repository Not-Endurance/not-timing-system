using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Features.Access;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Setup;
using NoTiming.Application.Contracts.Setup.Models;

namespace NoTiming.Api.Controllers;

public class AthleteController : CrudControllerBase<AthleteModel>
{
    readonly IEventAccess _access;

    public AthleteController(
        IFunctionLogger<AthleteController> logger,
        IMongoRepository<AthleteModel> athletes,
        ITelemetryService telemetry,
        IEventAccess access
    )
        : base(logger, athletes, telemetry)
    {
        _access = access;
    }

    /// <summary>Any signed-in user reads the athletes. Only staff also read the user that an athlete is linked to.</summary>
    protected override async Task<IEnumerable<AthleteModel>> LimitToCaller(IEnumerable<AthleteModel> items)
    {
        return await _access.IsStaff(User) ? items : items.Select(LinkedUsers.LeaveOut);
    }

    [HttpPost("athletes")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Create()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Create));
        TagRequest(request);
        LogInformation(request, nameof(Create));
        return await CreateCore(request);
    }

    [HttpPatch("athletes")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Update()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Update));
        TagRequest(request);
        LogInformation(request, nameof(Update));
        return await UpdateCore(request);
    }

    [HttpDelete("athletes/{id:int}")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Delete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Delete));
        TagRequest(request);
        LogInformation(request, nameof(Delete));
        return await DeleteCore(id);
    }

    [HttpDelete("athletes")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> DeleteMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(DeleteMany));
        TagRequest(request);
        LogInformation(request, nameof(DeleteMany));
        return await DeleteManyCore(request);
    }

    [HttpGet("athletes/{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Read));
        TagRequest(request);
        LogInformation(request, nameof(Read));
        return await ReadCore(id);
    }

    [HttpGet("athletes")]
    public async Task<IActionResult> ReadMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadMany));
        TagRequest(request);
        LogInformation(request, nameof(ReadMany));
        return await ReadManyCore(request);
    }
}
