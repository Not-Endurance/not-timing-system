namespace NC.Application.CRUD.Ports;

/// <summary>
/// The store refused the request with another 4xx answer, such as a write to a row that no longer exists (404), a
/// conflict (409) or a request that is not allowed (403). The same request gets the same answer, so it is not retried.
/// </summary>
public sealed class RefusedException : RepositoryException
{
    public RefusedException(string message, int? statusCode = null, Exception? inner = null)
        : base(message, statusCode, inner) { }
}
