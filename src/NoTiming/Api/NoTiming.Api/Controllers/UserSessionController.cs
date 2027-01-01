using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NC.Server.Authentication.Interface;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Base;
using NoTiming.Application.Contracts.Account;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Api.Controllers;

/// <summary>
/// A person's own event session. Every route needs a session, and a route that names or changes another person's
/// session is refused, so the Ui reads and writes only what the person who is signed in owns.
/// </summary>
[Authorize]
public class UserSessionController : CrudControllerBase<NoTimingUserSessionModel>
{
    readonly INoTimingUserSessionRepository _sessions;
    readonly IMongoRepository<ParticipationModel> _participations;

    public UserSessionController(
        IFunctionLogger<UserSessionController> logger,
        INoTimingUserSessionRepository sessions,
        IMongoRepository<NoTimingUserSessionModel> mongoSessions,
        IMongoRepository<ParticipationModel> participations,
        ITelemetryService telemetry
    )
        : base(logger, mongoSessions, telemetry)
    {
        _sessions = sessions;
        _participations = participations;
    }

    /// <summary>Adds or changes one number in the caller's snapshot selection, and returns what is stored for it.</summary>
    [HttpPatch("user-sessions/{eventId:int}/snapshots/{number:int}")]
    public async Task<IActionResult> SaveSnapshot(int eventId, int number)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(SaveSnapshot));
        TagRequest(request);
        LogInformation(request, nameof(SaveSnapshot));

        var change = await ReadBody<SnapshotSaveModel>(request);
        if (change?.Snapshot is not { } snapshot || snapshot.Number != number || string.IsNullOrWhiteSpace(snapshot.Name))
        {
            return InvalidPayload("The change must hold a named snapshot for the number in the address.");
        }

        if (!IsOwnedBy(change.UserIdentifier, User.GetRequiredSignedInUserId()))
        {
            return Forbidden();
        }

        return Ok(await _sessions.SaveSnapshot(eventId, change, HttpContext.RequestAborted));
    }

    /// <summary>
    /// Removes one number from the caller's snapshot selection, if its time is the one in the request. Returns what is
    /// still stored for the number otherwise.
    /// </summary>
    [HttpDelete("user-sessions/{eventId:int}/snapshots/{number:int}")]
    public async Task<IActionResult> RemoveSnapshot(int eventId, int number)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(RemoveSnapshot));
        TagRequest(request);
        LogInformation(request, nameof(RemoveSnapshot));

        var change = await ReadBody<SnapshotRemovalModel>(request);
        if (change?.Number != number)
        {
            return InvalidPayload("The change must name the number in the address.");
        }

        if (!IsOwnedBy(change.UserIdentifier, User.GetRequiredSignedInUserId()))
        {
            return Forbidden();
        }

        return Ok(await _sessions.RemoveSnapshot(eventId, change, HttpContext.RequestAborted));
    }

    /// <summary>Moves recorded times from the caller's snapshot selection to their history. Repeating it changes nothing.</summary>
    [HttpPost("user-sessions/{eventId:int}/snapshot-history")]
    public async Task<IActionResult> AppendSent(int eventId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(AppendSent));
        TagRequest(request);
        LogInformation(request, nameof(AppendSent));

        var change = await ReadBody<SentSnapshotsModel>(request);
        if (change?.Group is not { Entries.Length: > 0 } group || string.IsNullOrWhiteSpace(group.ChangeId))
        {
            return InvalidPayload("The group must have a change id and at least one snapshot.");
        }

        if (!IsOwnedBy(change.UserIdentifier, User.GetRequiredSignedInUserId()))
        {
            return Forbidden();
        }

        await _sessions.AppendSent(eventId, change, HttpContext.RequestAborted);
        return Ok();
    }

    [HttpPost("user-sessions/{eventId:int}/watches/{participationId:int}")]
    public async Task<IActionResult> Watch(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Watch));
        TagRequest(request);
        LogInformation(request, nameof(Watch));

        var participation = await _participations.Read(x => x.Id == participationId && x.EventId == eventId);
        if (participation == null)
        {
            return NotFound();
        }

        await _sessions.Watch(SignedInUserIdentifier(), eventId, participationId);
        return Ok();
    }

    [HttpDelete("user-sessions/{eventId:int}/watches/{participationId:int}")]
    public async Task<IActionResult> Unwatch(int eventId, int participationId)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Unwatch));
        TagRequest(request);
        LogInformation(request, nameof(Unwatch));

        await _sessions.Unwatch(SignedInUserIdentifier(), eventId, participationId);
        return Ok();
    }

    [HttpDelete("user-sessions/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Delete));
        TagRequest(request);
        LogInformation(request, nameof(Delete));

        var userId = User.GetRequiredSignedInUserId();

        var stored = await Repository.Read(id);
        if (stored is not null && !IsOwnedBy(stored.UserIdentifier, userId))
        {
            return Forbidden();
        }

        return await DeleteCore(id);
    }

    [HttpDelete("user-sessions/{eventId:int}/{id:int}")]
    public async Task<IActionResult> DeleteForEvent(int eventId, int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(DeleteForEvent));
        TagRequest(request);
        LogInformation(request, nameof(DeleteForEvent));

        var userId = User.GetRequiredSignedInUserId();

        // A session has its owner's id, so the id alone tells whose it is.
        if (id != userId)
        {
            return Forbidden();
        }

        await _sessions.Delete(new NoTimingUserSessionModel { Id = id, EventId = eventId });
        return Ok();
    }

    [HttpGet("user-sessions/{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(Read));
        TagRequest(request);
        LogInformation(request, nameof(Read));

        var userId = User.GetRequiredSignedInUserId();

        var stored = await Repository.Read(id);
        if (stored is not null && !IsOwnedBy(stored.UserIdentifier, userId))
        {
            return Forbidden();
        }

        return Ok(stored);
    }

    [HttpGet("user-sessions/by-user-identifier/{userIdentifier}")]
    public async Task<IActionResult> ReadByUserIdentifier(string userIdentifier)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadByUserIdentifier));
        TagRequest(request);
        LogInformation(request, nameof(ReadByUserIdentifier));

        var userId = User.GetRequiredSignedInUserId();

        var identifier = Uri.UnescapeDataString(userIdentifier);
        if (!IsOwnedBy(identifier, userId))
        {
            return Forbidden();
        }

        return Ok(await _sessions.ReadByUserIdentifier(identifier));
    }

    [HttpGet("user-sessions/{eventId:int}/by-user-identifier/{userIdentifier}")]
    public async Task<IActionResult> ReadByUserIdentifierAndEvent(int eventId, string userIdentifier)
    {
        var request = Request;
        using var activity = StartFunctionActivity(nameof(ReadByUserIdentifierAndEvent));
        TagRequest(request);
        LogInformation(request, nameof(ReadByUserIdentifierAndEvent));

        var userId = User.GetRequiredSignedInUserId();

        var identifier = Uri.UnescapeDataString(userIdentifier);
        if (!IsOwnedBy(identifier, userId))
        {
            return Forbidden();
        }

        return Ok(await _sessions.ReadByUserIdentifier(identifier, eventId));
    }

    string SignedInUserIdentifier()
    {
        return User.GetRequiredSignedInUserId().ToString(CultureInfo.InvariantCulture);
    }

    static bool IsOwnedBy(string? userIdentifier, int userId)
    {
        return string.Equals(userIdentifier, userId.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
