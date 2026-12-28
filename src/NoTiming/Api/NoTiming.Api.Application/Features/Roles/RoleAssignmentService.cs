using System.Security.Claims;
using NC.Server.Authentication;
using NC.Server.Authentication.Interface;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Application.Contracts.Account;

namespace NoTiming.Api.Application.Features.Roles;

/// <summary>Reads who holds which access role, and changes it by the rule in <see cref="RoleHierarchy"/>.</summary>
public sealed class RoleAssignmentService
{
    readonly IUserDirectory<NoTimingProfile> _users;
    readonly IUserRoles _roles;
    readonly ILogger<RoleAssignmentService> _logger;

    public RoleAssignmentService(
        IUserDirectory<NoTimingProfile> users,
        IUserRoles roles,
        ILogger<RoleAssignmentService> logger
    )
    {
        _users = users;
        _roles = roles;
        _logger = logger;
    }

    /// <summary>Everyone with an access role, highest role first and then by address.</summary>
    public async Task<PersonRoleModel[]> ReadHolders(CancellationToken cancellationToken = default)
    {
        var people = (await _users.ReadAll(cancellationToken)).Select(ToModel).ToArray();
        return
        [
            .. RoleHierarchy.Roles.SelectMany(role =>
                people.Where(x => x.Role == role).OrderBy(x => x.Email, StringComparer.OrdinalIgnoreCase)
            ),
        ];
    }

    /// <summary>
    /// The first people whose address contains the term. Rows from before identity can repeat an address. Once one row
    /// has proved it, only that row can sign in, so the others are left out.
    /// </summary>
    public async Task<PersonRoleModel[]> Search(string? email, CancellationToken cancellationToken = default)
    {
        var term = email?.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return [];
        }

        var users = await _users.ReadAll(cancellationToken);
        return
        [
            .. users
                .Where(x => x.Email?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
                .GroupBy(x => x.Email!, StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .SelectMany(x => x.Any(y => y.HasProvedEmail) ? x.Where(y => y.HasProvedEmail) : x)
                .Take(RoleConstants.SEARCH_LIMIT)
                .Select(ToModel),
        ];
    }

    /// <summary>
    /// Gives the person the role, or takes theirs away when it is null. Refused unless both the role and the person's
    /// current role are below the highest role of <paramref name="actor"/>.
    /// </summary>
    public async Task<RoleChangeOutcome> Assign(
        ClaimsPrincipal actor,
        int userId,
        string? role,
        CancellationToken cancellationToken = default
    )
    {
        var own = RoleHierarchy.HighestOf(actor.FindAll(ClaimTypes.Role).Select(x => x.Value));
        if (role is not null && !RoleHierarchy.Below(own).Contains(role))
        {
            return RoleChangeOutcome.Refused;
        }

        var outcome = await _roles.Change(
            userId,
            roles =>
                RoleHierarchy.CanChange(own, RoleHierarchy.HighestOf(roles))
                    ? RoleHierarchy.Replace(roles, role)
                    : null,
            cancellationToken
        );

        _logger.LogInformation(
            "User {ActorId} set the role of user {UserId} to {Role}: {Outcome}",
            actor.GetSignedInUserId(),
            userId,
            role ?? "none",
            outcome
        );
        return outcome;
    }

    static PersonRoleModel ToModel(AuthenticatedUser<NoTimingProfile> user)
    {
        return new PersonRoleModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            Name = user.Name ?? user.DisplayName,
            Role = RoleHierarchy.HighestOf(user.Roles),
        };
    }
}
