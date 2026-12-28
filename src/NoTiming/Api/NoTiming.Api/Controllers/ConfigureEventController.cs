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

    /// <summary>The setups the caller may run. A signed-in user who runs none gets an empty list.</summary>
    [HttpGet("configure-event")]
    public async Task<IActionResult> List()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(List));
        TagRequest(request);
        LogInformation(request, nameof(List));

        var runnable = new List<ConfigureEventModel>();
        foreach (var configureEvent in await _configureEvents.ReadMany() ?? [])
        {
            if (await _access.CanRun(User, configureEvent.Id))
            {
                runnable.Add(configureEvent);
            }
        }

        return Ok(runnable);
    }

    [HttpGet("configure-event/{eventId:int}")]
    [Authorize(Policy = AccessPolicies.RUN_EVENT)]
    public async Task<IActionResult> QueryById(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(QueryById));
        TagRequest(request);
        LogInformation(request, nameof(QueryById));

        return Ok(await _configureEvents.Read(eventId));
    }

    [HttpPatch("configure-event")]
    public async Task<IActionResult> Update()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Update));
        TagRequest(request);
        LogInformation(request, nameof(Update));

        var document = await ReadBody<ConfigureEventModel>(request);
        if (!await _access.CanRun(User, document.Id))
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
}
