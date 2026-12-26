namespace NC.Application.CRUD.Ports;

/// <summary>
/// The store failed or did not answer: a 5xx, a dropped connection or a timeout. The same request may be sent again, so
/// the change listener retries it.
/// </summary>
public sealed class StoreException : RepositoryException
{
    public StoreException(string message, int? statusCode = null, Exception? inner = null)
        : base(message, statusCode, inner) { }
}
