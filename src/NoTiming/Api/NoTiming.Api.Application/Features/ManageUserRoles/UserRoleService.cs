using System.Security.Claims;
using NC.Server.Authentication;
using NC.Server.Authentication.Interface;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Application.Contracts.Account;

namespace NoTiming.Api.Application.Features.ManageUserRoles;

/// <summary>Reads who holds which user role, and changes it by the rule in <see cref="UserRoleHierarchy"/>.</summary>
public sealed class UserRoleService
{
    readonly IUserRepository _users;
    readonly ILogger<UserRoleService> _logger;

    public UserRoleService(IUserRepository users, ILogger<UserRoleService> logger)
    {
        _users = users;
        _logger = logger;
    }

    /// <summary>Everyone with a user role, highest role first and then by address.</summary>
    public async Task<UserRoleModel[]> ReadHolders(CancellationToken cancellationToken = default)
    {
        var people = (await _users.ReadMany<NoTimingProfile>(cancellationToken)).Select(ToModel).ToArray();
        return
        [
            .. UserRoleHierarchy.Roles.SelectMany(role =>
                people.Where(x => x.Role == role).OrderBy(x => x.Email, StringComparer.OrdinalIgnoreCase)
            ),
        ];
    }

    /// <summary>
    /// The first people whose address contains the term. Rows from before identity can repeat an address. Once one row
    /// has proved it, only that row can sign in, so the others are left out.
    /// </summary>
    public async Task<UserRoleModel[]> Search(string? email, CancellationToken cancellationToken = default)
    {
        var term = email?.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return [];
        }

        var users = await _users.ReadMany<NoTimingProfile>(cancellationToken);
        return
        [
            .. users
                .Where(x => x.Email?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
                .GroupBy(x => x.Email!, StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .SelectMany(x => x.Any(y => y.HasProvedEmail) ? x.Where(y => y.HasProvedEmail) : x)
                .Take(UserRoleConstants.SEARCH_LIMIT)
                .Select(ToModel),
        ];
    }

    /// <summary>
    /// Gives the person the role, or takes theirs away when it is null. Refused unless both the role and the person's
    /// current role are below the highest role of <paramref name="actor"/>.
    /// </summary>
    public async Task<UserRoleChangeOutcome> Assign(
        ClaimsPrincipal actor,
        int userId,
        string? role,
        CancellationToken cancellationToken = default
    )
    {
        var own = UserRoleHierarchy.HighestOf(actor.FindAll(ClaimTypes.Role).Select(x => x.Value));
        if (role is not null && !UserRoleHierarchy.Below(own).Contains(role))
        {
            return UserRoleChangeOutcome.Refused;
        }

        var outcome = await _users.ChangeRoles(
            userId,
            roles =>
                UserRoleHierarchy.CanChange(own, UserRoleHierarchy.HighestOf(roles))
                    ? UserRoleHierarchy.Replace(roles, role)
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

    static UserRoleModel ToModel(AuthenticatedUser<NoTimingProfile> user)
    {
        return new UserRoleModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            Name = user.Name ?? user.DisplayName,
            Role = UserRoleHierarchy.HighestOf(user.Roles),
        };
    }
}
