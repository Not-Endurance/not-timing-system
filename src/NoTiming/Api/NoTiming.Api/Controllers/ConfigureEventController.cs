using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NC.Application.CRUD.Ports;
using NoTiming.Api.Application.Features.Access;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Setup;
using NoTiming.Application.Contracts.Setup.Models;

namespace NoTiming.Api.Controllers;

public class ConfigureEventController : ApiControllerBase
{
    readonly IRepository<ConfigureEventModel> _configureEvents;
    readonly IConfigureEventMutationGuard _mutationGuard;
    readonly IEventAccess _access;

    public ConfigureEventController(
        IRepository<ConfigureEventModel> configureEventRepository,
        IConfigureEventMutationGuard mutationGuard,
        IEventAccess access,
        IFunctionLogger<ConfigureEventController> logger,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _configureEvents = configureEventRepository;
        _mutationGuard = mutationGuard;
        _access = access;
    }

    [HttpPost("configure-event")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Insert()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Insert));
        TagRequest(request);
        LogInformation(request, nameof(Insert));

        var document = await ReadBody<ConfigureEventModel>(request);
        await _configureEvents.Create(document);
        return Ok();
    }

    /// <summary>Every setup, for any signed-in user. The linked users are only in the setups that the caller may operate.</summary>
    [HttpGet("configure-event")]
    public async Task<IActionResult> List()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(List));
        TagRequest(request);
        LogInformation(request, nameof(List));

        var visible = new List<ConfigureEventModel>();
        foreach (var configureEvent in await _configureEvents.ReadMany() ?? [])
        {
            visible.Add(await LimitToCaller(configureEvent));
        }

        return Ok(visible);
    }

    [HttpGet("configure-event/{id:int}")]
    public async Task<IActionResult> QueryById(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(QueryById));
        TagRequest(request);
        LogInformation(request, nameof(QueryById));

        var configureEvent = await _configureEvents.Read(id);
        return Ok(configureEvent == null ? null : await LimitToCaller(configureEvent));
    }

    [HttpPatch("configure-event")]
    public async Task<IActionResult> Update()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Update));
        TagRequest(request);
        LogInformation(request, nameof(Update));

        var document = await ReadBody<ConfigureEventModel>(request);
        if (!await _access.CanOperate(User, document.Id))
        {
            return Forbidden();
        }

        await _mutationGuard.EnsureCanMutate(document.Id);
        await _configureEvents.Update(document);
        return Ok();
    }

    [HttpDelete("configure-event/{id:int}")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Delete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Delete));
        TagRequest(request);
        LogInformation(request, nameof(Delete));

        await _mutationGuard.EnsureCanMutate(id);
        var configureEvent = await _configureEvents.Read(id);
        if (configureEvent == null)
        {
            return Ok();
        }

        await _configureEvents.Delete(configureEvent);
        return Ok();
    }

    [HttpDelete("configure-event")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> DeleteMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(DeleteMany));
        TagRequest(request);
        LogInformation(request, nameof(DeleteMany));

        var configureEvents = await ReadBody<ConfigureEventModel[]>(request);
        await _mutationGuard.EnsureCanMutate(configureEvents.Select(x => x.Id));
        await _configureEvents.DeleteMany(configureEvents);
        return Ok();
    }

    async Task<ConfigureEventModel> LimitToCaller(ConfigureEventModel configureEvent)
    {
        return await _access.CanOperate(User, configureEvent.Id)
            ? configureEvent
            : LinkedUsers.LeaveOut(configureEvent);
    }
}
