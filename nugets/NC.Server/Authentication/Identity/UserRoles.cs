using Microsoft.AspNetCore.Identity;
using NC.Server.Authentication.Interface;

namespace NC.Server.Authentication.Identity;

internal sealed class UserRoles : IUserRoles
{
    readonly IIdentityUserRepository _users;

    public UserRoles(IIdentityUserRepository users)
    {
        _users = users;
    }

    public async Task<RoleChangeOutcome> Change(
        int userId,
        Func<IReadOnlyCollection<string>, string[]?> change,
        CancellationToken cancellationToken = default
    )
    {
        var outcome = RoleChangeOutcome.UserNotFound;
        await _users.Change(
            userId,
            async user =>
            {
                if (change(user.Roles) is not { } roles)
                {
                    outcome = RoleChangeOutcome.Refused;
                    return IdentityResult.Success;
                }

                var result = await _users.UpdateRoles(user, roles, cancellationToken);
                outcome = result.Succeeded ? RoleChangeOutcome.Changed : RoleChangeOutcome.Conflict;
                return result;
            },
            cancellationToken
        );
        return outcome;
    }
}
