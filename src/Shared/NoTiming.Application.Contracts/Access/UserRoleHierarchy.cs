using System.Security.Claims;

namespace NoTiming.Application.Contracts.Access;

/// <summary>
/// The order of the user roles, and the rule that follows from it: a person changes only people below them, and only to
/// roles below their own. Nobody is below themselves, so nobody changes their own role.
/// </summary>
public static class UserRoleHierarchy
{
    public static string? HighestOf(IEnumerable<string> roles)
    {
        return Roles.FirstOrDefault(roles.Contains);
    }

    /// <summary>The role itself and every role above it: the roles that carry its access.</summary>
    public static string[] AtLeast(string role)
    {
        return [.. Roles.TakeWhile(x => x != role), role];
    }

    /// <summary>Whether the user has the role or a higher one.</summary>
    public static bool HasAtLeast(ClaimsPrincipal user, string role)
    {
        return AtLeast(role).Any(user.IsInRole);
    }

    /// <summary>The roles that a person whose highest role is <paramref name="own"/> may give and take away.</summary>
    public static IReadOnlyList<string> Below(string? own)
    {
        return [.. Roles.SkipWhile(x => x != own).Skip(1)];
    }

    /// <summary>
    /// Whether a person whose highest role is <paramref name="own"/> may change the role of someone whose highest role is
    /// <paramref name="current"/>.
    /// </summary>
    public static bool CanChange(string? own, string? current)
    {
        var below = Below(own);
        return below.Count > 0 && (current is null || below.Contains(current));
    }

    /// <summary>The roles with their user roles replaced by <paramref name="role"/>, or by none. Other values are kept.</summary>
    public static string[] Replace(IEnumerable<string> roles, string? role)
    {
        var others = roles.Where(x => !Roles.Contains(x));
        return role is null ? [.. others] : [.. others, role];
    }

    /// <summary>The user roles, highest first. Any other value in a user's roles gives no access.</summary>
    public static IReadOnlyList<string> Roles { get; } = [UserRoles.ADMIN, UserRoles.OWNER, UserRoles.MANAGER];
}
