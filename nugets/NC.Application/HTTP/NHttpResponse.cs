using System.Net;
using System.Text;
using NC.Application.CRUD.Ports;
using NC.Serialization.JSON;
using NC.Structures;

namespace NC.Application.HTTP;

/// <summary>
/// The answer to one request: its status and body, as received. A failed status is an answer, so the client returns it.
/// <see cref="EnsureSuccess"/> turns a failed status into the repository exception it calls for, where a caller needs one.
/// </summary>
public sealed class NHttpResponse
{
    readonly string _request;

    public NHttpResponse(
        string request,
        HttpStatusCode statusCode,
        byte[] content,
        string? contentType,
        string? fileName
    )
    {
        _request = request;
        StatusCode = statusCode;
        Content = content;
        ContentType = contentType;
        FileName = fileName;
    }

    /// <summary>The status code the server answered with.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>The body exactly as received.</summary>
    public byte[] Content { get; }

    /// <summary>The body read as UTF-8 text.</summary>
    public string Text => Encoding.UTF8.GetString(Content);

    public string? ContentType { get; }

    public string? FileName { get; }

    public bool IsSuccessStatusCode => (int)StatusCode is >= 200 and <= 299;

    /// <summary>
    /// Returns this response when its status is a success. Otherwise throws the <see cref="RepositoryException"/> that the
    /// status calls for: 401 is <see cref="UnauthorizedException"/>, 400 is <see cref="RequestRejectedException"/>, 429 is
    /// <see cref="RateLimitedException"/>, 5xx is <see cref="StoreException"/>, and any other status is <see cref="RefusedException"/>.
    /// </summary>
    public NHttpResponse EnsureSuccess()
    {
        if (IsSuccessStatusCode)
        {
            return this;
        }

        throw CreateException();
    }

    /// <summary>Reads the body as the store's result. An empty body is a success with no data.</summary>
    public Result<T> ReadResult<T>()
        where T : class
    {
        return string.IsNullOrWhiteSpace(Text) ? Result.Success<T>(null!) : Text.FromJson<Result<T>>();
    }

    RepositoryException CreateException()
    {
        var code = (int)StatusCode;
        var message = string.IsNullOrWhiteSpace(Text)
            ? $"{_request} failed with status code {code}."
            : $"{_request} failed with status code {code}. {Text}";
        return code switch
        {
            401 => new UnauthorizedException(message),
            400 => new RequestRejectedException(message, code),
            429 => new RateLimitedException(message, code),
            >= 500 => new StoreException(message, code),
            _ => new RefusedException(message, code),
        };
    }
}
