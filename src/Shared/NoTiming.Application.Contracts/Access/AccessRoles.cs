namespace NoTiming.Application.Contracts.Access;

/// <summary>
/// The access roles stored on a user account. A higher role may do everything a lower one may. Their order is in
/// <see cref="RoleHierarchy"/>.
/// <list type="bullet">
/// <item><see cref="ADMIN"/>: makes people owners and managers. It is set only on the user row, never through the app.</item>
/// <item><see cref="OWNER"/>: makes people managers.</item>
/// <item>
/// <see cref="MANAGER"/>: creates events, runs any event, and edits what events share: athletes, horses, clubs, countries
/// and settings.
/// </item>
/// </list>
/// </summary>
public static class AccessRoles
{
    public const string ADMIN = "Admin";
    public const string OWNER = "Owner";
    public const string MANAGER = "Manager";
}
