using NC.Exceptions;

namespace NC.Application.CRUD.Ports;

/// <summary>
/// The error a repository throws when its store did not do what was asked. Each kind of failure has its own derived
/// type, so a caller that needs to tell them apart catches that type. A <see cref="ValidationException"/> is not one of
/// these: a refusal that a person must act on is reported as a validation failure, and a developer error is not.
/// </summary>
public abstract class RepositoryException : ApplicationException
{
    protected RepositoryException(string message, int? statusCode, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
    }

    /// <summary>The HTTP status of the answer, or null when no answer came.</summary>
    public int? StatusCode { get; }
}
