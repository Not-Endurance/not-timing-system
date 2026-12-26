namespace NC.Server.Authentication.Interface;

/// <summary>
/// The users, with their profiles, for the app's own lookups. The module owns the users; the app reads them through this,
/// never from the collection.
/// </summary>
public interface IUserDirectory<TProfile>
    where TProfile : class, new()
{
    Task<IReadOnlyList<AuthenticatedUser<TProfile>>> ReadAll(CancellationToken cancellationToken = default);
}
