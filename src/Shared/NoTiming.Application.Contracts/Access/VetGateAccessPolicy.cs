using System.Security.Claims;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Contracts.Access;

/// <summary>
/// Who records vet-gate exams in an event: a manager, its operators, and its officials with one of
/// <see cref="OfficialRoles"/>. The apps ask it what to show, and the API asks it again on every write.
/// </summary>
public static class VetGateAccessPolicy
{
    /// <param name="user">The signed-in user, for their user roles.</param>
    /// <param name="isOperator">Whether the user is an operator of the event.</param>
    /// <param name="officialRoles">The roles that the user has as an official of the event.</param>
    public static bool CanRecord(ClaimsPrincipal user, bool isOperator, IEnumerable<OfficialRole> officialRoles)
    {
        return user.Identity?.IsAuthenticated == true
            && (
                isOperator
                || UserRoleHierarchy.HasAtLeast(user, UserRoles.MANAGER)
                || officialRoles.Any(OfficialRoles.Contains)
            );
    }

    public static IReadOnlyList<OfficialRole> OfficialRoles { get; } =
        [
            OfficialRole.Steward,
            OfficialRole.ChiefSteward,
            OfficialRole.GroundJury,
            OfficialRole.GroundJuryPresident,
            OfficialRole.VeterinaryWriter,
        ];
}
