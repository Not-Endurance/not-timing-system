using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoTiming.Api.Application.Features.TrackRecords;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.TrackRecords;
using NoTiming.Domain.Core.Objects.TrackRecords;

namespace NoTiming.Api.Controllers;

/// <summary>The rides of one athlete or horse in all past events. Any signed-in user reads them.</summary>
[Authorize]
public class TrackRecordController : ApiControllerBase
{
    readonly TrackRecordService _service;

    public TrackRecordController(
        IFunctionLogger<TrackRecordController> logger,
        TrackRecordService service,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _service = service;
    }

    [HttpGet("track-records/{kind}")]
    public async Task<IActionResult> ReadSubjects(TrackRecordKind kind)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadSubjects));
        TagRequest(request);
        LogInformation(request, nameof(ReadSubjects));

        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var subjects = await _service.ReadSubjects(kind);
        return Ok(subjects.Select(TrackRecordSubjectModel.MapFrom).ToArray());
    }

    [HttpGet("track-records/{kind}/{id:int}")]
    public async Task<IActionResult> Read(TrackRecordKind kind, int id, [FromQuery] string? name)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Read));
        TagRequest(request);
        LogInformation(request, nameof(Read));

        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var record = await _service.Read(kind, id, name);
        return record == null ? NotFound() : Ok(TrackRecordModel.MapFrom(record));
    }
}
