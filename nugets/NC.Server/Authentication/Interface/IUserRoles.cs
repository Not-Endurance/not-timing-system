namespace NC.Server.Authentication.Interface;

/// <summary>
/// Changes the roles stored on a user. The app defines the roles and who may change them; the module only stores them.
/// A change takes effect on the user's next request, because each request reads the roles from the user row.
/// </summary>
public interface IUserRoles
{
    /// <summary>
    /// Replaces the user's roles with what <paramref name="change"/> returns for the stored ones, or leaves them when it
    /// returns null. It may run more than once: when another request changes the user in between, it is asked again with
    /// the roles then stored.
    /// </summary>
    Task<RoleChangeOutcome> Change(
        int userId,
        Func<IReadOnlyCollection<string>, string[]?> change,
        CancellationToken cancellationToken = default
    );
}
