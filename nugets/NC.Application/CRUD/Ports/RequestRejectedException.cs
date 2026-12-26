namespace NC.Application.CRUD.Ports;

/// <summary>
/// The store answered 400: the request was malformed or used something the store does not accept, such as an unsupported
/// filter or a member the endpoint does not take. This is a developer error, not something a person can fix by
/// changing their input, so it is never sent again unchanged and never shown as a validation message.
/// </summary>
public sealed class RequestRejectedException : RepositoryException
{
    public RequestRejectedException(string message, int? statusCode = null, Exception? inner = null)
        : base(message, statusCode, inner) { }
}
