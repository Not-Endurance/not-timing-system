namespace NC.Server.Authentication.Interface;

/// <summary>
/// The users, for the app's own lookups and roles. The module owns the users, so the app never gets the stored row, which
/// holds passkeys and sign-in data.
/// </summary>
public interface IUserRepository
{
    /// <summary>Every user, with the app's profile.</summary>
    Task<IReadOnlyList<AuthenticatedUser<TProfile>>> ReadMany<TProfile>(CancellationToken cancellationToken = default)
        where TProfile : class, new();

    /// <summary>
    /// Replaces the user's roles with what <paramref name="change"/> returns for the stored ones, or leaves them when it
    /// returns null. It may run more than once: when another request changes the user in between, it is asked again with
    /// the roles then stored. The app defines the roles and who may change them. A change takes effect on the user's next
    /// request, because each request reads the roles from the user row.
    /// </summary>
    Task<UserRoleChangeOutcome> ChangeRoles(
        int userId,
        Func<IReadOnlyCollection<string>, string[]?> change,
        CancellationToken cancellationToken = default
    );
}
