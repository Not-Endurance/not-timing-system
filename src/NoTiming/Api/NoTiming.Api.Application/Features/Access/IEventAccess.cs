using System.Security.Claims;
using NoTiming.Application.Contracts.Access;

namespace NoTiming.Api.Application.Features.Access;

/// <summary>
/// Decides who may operate an event: a manager operates any event, and an operator the events they are listed on. Operating
/// covers everything from the setup to the results: starting, resetting, deactivating, participations and the judge hub.
/// </summary>
public interface IEventAccess
{
    Task<bool> CanOperate(ClaimsPrincipal user, int eventId);

    /// <summary>What <see cref="VetGateAccessPolicy"/> answers for the user's roles in the event.</summary>
    Task<bool> CanRecordVetGate(ClaimsPrincipal user, int eventId);

    /// <summary>Whether the user is a manager or an operator of at least one event.</summary>
    Task<bool> IsStaff(ClaimsPrincipal user);
}
