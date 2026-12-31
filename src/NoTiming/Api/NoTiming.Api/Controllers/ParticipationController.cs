using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NC.Server.Authentication.Interface;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Features.Access;
using NoTiming.Api.Application.Features.Participations;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Core.Commands;
using NoTiming.Application.Contracts.Core.Models;

namespace NoTiming.Api.Controllers;

/// <summary>
/// Participations. The stored state is read and set up here, and the judge commands that change a running participation
/// are here too. Each command runs its rule in the API and returns the new state of the participation.
/// </summary>
public class ParticipationController : EventScopedControllerBase<ParticipationModel>
{
    readonly ParticipationApiService _commands;

    public ParticipationController(
        IFunctionLogger<ParticipationController> logger,
        IMongoRepository<ParticipationModel> participations,
        ITelemetryService telemetry,
        IEventAccess access,
        ParticipationApiService commands
    )
        : base(logger, participations, telemetry, access)
    {
        _commands = commands;
    }

    [HttpPost("participations")]
    public async Task<IActionResult> Create()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Create));
        TagRequest(request);
        LogInformation(request, nameof(Create));
        return await CreateCore(request);
    }

    [HttpPatch("participations")]
    public async Task<IActionResult> Update()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Update));
        TagRequest(request);
        LogInformation(request, nameof(Update));
        return await UpdateCore(request);
    }

    [HttpDelete("participations/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Delete));
        TagRequest(request);
        LogInformation(request, nameof(Delete));
        return await DeleteCore(id);
    }

    [HttpDelete("participations")]
    public async Task<IActionResult> DeleteMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(DeleteMany));
        TagRequest(request);
        LogInformation(request, nameof(DeleteMany));
        return await DeleteManyCore(request);
    }

    [HttpGet("participations/{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Read(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Read));
        TagRequest(request);
        LogInformation(request, nameof(Read));
        return await ReadCore(id);
    }

    [HttpGet("participations")]
    [AllowAnonymous]
    public async Task<IActionResult> ReadMany()
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadMany));
        TagRequest(request);
        LogInformation(request, nameof(ReadMany));
        return await ReadManyCore(request);
    }

    [HttpPost("participations/{eventId:int}/phase")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> UpdatePhase(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(UpdatePhase));
        TagRequest(request);
        LogInformation(request, nameof(UpdatePhase));
        var model = await ReadBody<PhaseUpdateModel>(request);
        return Ok(await _commands.UpdatePhase(eventId, model));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/representation")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> SetRepresentation(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(SetRepresentation));
        TagRequest(request);
        LogInformation(request, nameof(SetRepresentation));
        var model = await ReadBody<ToggleModel>(request);
        return Ok(await _commands.SetRepresentation(eventId, participationId, model.IsRequested));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/inspection")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> SetInspection(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(SetInspection));
        TagRequest(request);
        LogInformation(request, nameof(SetInspection));
        var model = await ReadBody<ToggleModel>(request);
        return Ok(await _commands.SetInspection(eventId, participationId, model.IsRequested));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/vet-gate")]
    [Authorize(Policy = AccessPolicies.RECORD_VET_GATE)]
    public async Task<IActionResult> RecordVetGate(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(RecordVetGate));
        TagRequest(request);
        LogInformation(request, nameof(RecordVetGate));
        var userId = User.GetRequiredSignedInUserId();
        var model = await ReadBody<RecordVetGateModel>(request);
        return Ok(await _commands.RecordVetGate(userId, eventId, participationId, model));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/withdraw")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> Withdraw(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Withdraw));
        TagRequest(request);
        LogInformation(request, nameof(Withdraw));
        return Ok(await _commands.Withdraw(eventId, participationId));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/retire")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> Retire(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Retire));
        TagRequest(request);
        LogInformation(request, nameof(Retire));
        return Ok(await _commands.Retire(eventId, participationId));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/finish-not-ranked")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> FinishNotRanked(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(FinishNotRanked));
        TagRequest(request);
        LogInformation(request, nameof(FinishNotRanked));
        var model = await ReadBody<FinishNotRankedModel>(request);
        return Ok(await _commands.FinishNotRanked(eventId, participationId, model.Reason));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/disqualify")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> Disqualify(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Disqualify));
        TagRequest(request);
        LogInformation(request, nameof(Disqualify));
        var model = await ReadBody<DisqualifyModel>(request);
        return Ok(await _commands.Disqualify(eventId, participationId, model.Codes, model.Reason));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/fail-to-qualify")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> FailToQualify(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(FailToQualify));
        TagRequest(request);
        LogInformation(request, nameof(FailToQualify));
        var model = await ReadBody<FailToQualifyModel>(request);
        return Ok(await _commands.FailToQualify(eventId, participationId, model.Codes, model.Reason));
    }

    [HttpPost("participations/{eventId:int}/{participationId:int}/restore")]
    [Authorize(Policy = AccessPolicies.OPERATE_EVENT)]
    public async Task<IActionResult> RestoreQualification(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(RestoreQualification));
        TagRequest(request);
        LogInformation(request, nameof(RestoreQualification));
        return Ok(await _commands.RestoreQualification(eventId, participationId));
    }
}
