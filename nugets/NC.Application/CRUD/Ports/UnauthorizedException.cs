namespace NC.Application.CRUD.Ports;

/// <summary>
/// The store refused the request because the caller is not signed in: a 401. The HTTP client throws it for every request,
/// so repositories and direct callers catch the same type. A signed-out visitor is refused on purpose, which callers
/// treat as the anonymous answer rather than a fault.
/// </summary>
public sealed class UnauthorizedException : RepositoryException
{
    public UnauthorizedException(string message, Exception? inner = null)
        : base(message, 401, inner) { }
}
