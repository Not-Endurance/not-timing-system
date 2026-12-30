using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NC.Application.CRUD.Ports;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Api.Application.Event;

public class EventInformationController : ApiControllerBase
{
    readonly IRepository<EventInformationModel> _events;
    readonly IEventInformationResetService _resetService;
    readonly IEventInformationBusinessService _businessService;

    public EventInformationController(
        IFunctionLogger<EventInformationController> logger,
        IRepository<EventInformationModel> events,
        IEventInformationResetService resetService,
        IEventInformationBusinessService businessService,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _events = events;
        _resetService = resetService;
        _businessService = businessService;
    }

    [HttpPost("event")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Create()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Create));
        TagRequest(request);
        LogInformation(request, nameof(Create));

        var payload = await ReadBody<EventInformationModel>(request);
        await _events.Create(payload);
        return Ok();
    }

    [HttpGet("event/{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Read(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Read));
        TagRequest(request);
        LogInformation(request, nameof(Read));

        return Ok(await _events.Read(x => x.Id == id));
    }

    [HttpGet("event")]
    [AllowAnonymous]
    public async Task<IActionResult> List()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(List));
        TagRequest(request);
        LogInformation(request, nameof(List));

        return Ok(await _events.ReadMany() ?? []);
    }

    [HttpGet("event/active")]
    [AllowAnonymous]
    public async Task<IActionResult> ListActive()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ListActive));
        TagRequest(request);
        LogInformation(request, nameof(ListActive));

        return Ok(await _businessService.ReadActive());
    }

    [HttpGet("event/past")]
    [AllowAnonymous]
    public async Task<IActionResult> ListPast()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ListPast));
        TagRequest(request);
        LogInformation(request, nameof(ListPast));

        var events = await _businessService.ReadPast();
        return Ok(events);
    }

    [HttpDelete("event/{id:int}")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Delete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Delete));
        TagRequest(request);
        LogInformation(request, nameof(Delete));

        var document = await _events.Read(x => x.Id == id);
        if (document == null)
        {
            return Ok();
        }

        await _events.DeleteMany(x => x.Id == id);
        return Ok();
    }

    [HttpDelete("event/{eventId:int}/reset")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> Reset(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Reset));
        TagRequest(request);
        LogInformation(request, nameof(Reset));

        await _resetService.Reset(eventId);
        return Ok();
    }

    [HttpPost("event/{eventId:int}/deactivate")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> Deactivate(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Deactivate));
        TagRequest(request);
        LogInformation(request, nameof(Deactivate));

        await _businessService.Deactivate(eventId);
        return Ok();
    }

    [HttpPost("event/{id:int}/reopen")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Reopen(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Reopen));
        TagRequest(request);
        LogInformation(request, nameof(Reopen));

        await _businessService.Reopen(id);
        return Ok();
    }

    [HttpPost("event/{eventId:int}/start")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> Start(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Start));
        TagRequest(request);
        LogInformation(request, nameof(Start));

        return Ok(await _businessService.Start(eventId));
    }
}
