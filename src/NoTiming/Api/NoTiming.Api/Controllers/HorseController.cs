using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NC.Application.CRUD.Ports;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Setup;
using NoTiming.Application.Contracts.Setup.Models;

namespace NoTiming.Api.Controllers;

public class HorseController : ApiControllerBase
{
    readonly IRepository<HorseModel> _horses;

    public HorseController(
        IFunctionLogger<HorseController> logger,
        IRepository<HorseModel> horses,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _horses = horses;
    }

    [HttpPost("horses")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Insert()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Insert));
        TagRequest(request);
        LogInformation(request, nameof(Insert));

        var document = await ReadBody<HorseModel>(request);
        await _horses.Create(document);
        return Ok();
    }

    [HttpPatch("horses")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Update()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Update));
        TagRequest(request);
        LogInformation(request, nameof(Update));

        var document = await ReadBody<HorseModel>(request);
        await _horses.Update(document);
        return Ok();
    }

    [HttpDelete("horses/{id:int}/safe")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> SafeDelete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(SafeDelete));
        TagRequest(request);
        LogInformation(request, nameof(SafeDelete));

        var horse = await _horses.Read(id);
        if (horse == null)
        {
            return Ok();
        }

        await _horses.Delete(horse);
        return Ok();
    }

    [HttpDelete("horses/{id:int}")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Delete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Delete));
        TagRequest(request);
        LogInformation(request, nameof(Delete));

        var horse = await _horses.Read(id);
        if (horse == null)
        {
            return Ok();
        }

        await _horses.Delete(horse);
        return Ok();
    }

    [HttpDelete("horses")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> DeleteMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(DeleteMany));
        TagRequest(request);
        LogInformation(request, nameof(DeleteMany));

        var horses = await ReadBody<HorseModel[]>(request);
        await _horses.DeleteMany(horses);
        return Ok();
    }

    [HttpGet("horses/{id:int}")]
    [Authorize(Policy = AccessPolicies.STAFF)]
    public async Task<IActionResult> GetOne(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(GetOne));
        TagRequest(request);
        LogInformation(request, nameof(GetOne));

        return Ok(await _horses.Read(id));
    }

    [HttpGet("horses")]
    [Authorize(Policy = AccessPolicies.STAFF)]
    public async Task<IActionResult> List()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(List));
        TagRequest(request);
        LogInformation(request, nameof(List));

        return Ok(await _horses.ReadMany() ?? []);
    }
}
