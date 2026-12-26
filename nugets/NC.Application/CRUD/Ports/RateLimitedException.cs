namespace NC.Application.CRUD.Ports;

/// <summary>
/// The store refused the request for now because the caller sent too many: a 429. The same request may be sent again
/// later, so the change listener retries it.
/// </summary>
public sealed class RateLimitedException : RepositoryException
{
    public RateLimitedException(string message, int? statusCode = null, Exception? inner = null)
        : base(message, statusCode, inner) { }
}
