using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NC.Application.CRUD.Ports;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Application.Contracts.Shared.Models;

namespace NoTiming.Api.Controllers;

public class CountryController : ApiControllerBase
{
    readonly IRepository<CountryModel> _countries;

    public CountryController(
        IFunctionLogger<CountryController> logger,
        IRepository<CountryModel> countries,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _countries = countries;
    }

    [HttpPost("countries")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Insert()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Insert));
        TagRequest(request);
        LogInformation(request, nameof(Insert));

        var document = await ReadBody<CountryModel>(request);
        await _countries.Create(document);
        return Ok();
    }

    [HttpPatch("countries")]
    [Authorize(Policy = AccessPolicies.MANAGER)]
    public async Task<IActionResult> Update()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Update));
        TagRequest(request);
        LogInformation(request, nameof(Update));

        var document = await ReadBody<CountryModel>(request);
        await _countries.Update(document);
        return Ok();
    }

    [HttpGet("countries")]
    [AllowAnonymous]
    public async Task<IActionResult> List()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(List));
        TagRequest(request);
        LogInformation(request, nameof(List));

        return Ok(await _countries.ReadMany() ?? []);
    }
}
