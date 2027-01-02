using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NC.Application.Identity;
using NC.Serialization.JSON;

namespace NC.Application.HTTP;

/// <summary>
/// Sends requests and returns what the server answered, whatever its status. A request that gets no answer at all, such
/// as a refused connection or a timeout, still throws. A caller that needs a successful status calls
/// <see cref="NHttpResponse.EnsureSuccess"/>.
/// </summary>
public class ApiClient
{
    readonly string _baseUrl;
    readonly HttpClient _httpClient;
    readonly IClientIdentity _identity;
    readonly ILogger<ApiClient> _logger;

    public ApiClient(
        IHttpClientFactory httpClientFactory,
        IClientIdentity identity,
        ILogger<ApiClient> logger,
        IOptions<NHttpSettings> options
    )
    {
        _baseUrl = options.Value.Url!;
        _httpClient = httpClientFactory.CreateClient(nameof(ApiClient));
        _identity = identity;
        _logger = logger;
    }

    public Task<NHttpResponse> Get(string endpoint)
    {
        return Send(HttpMethod.Get, endpoint, null, CancellationToken.None);
    }

    public Task<NHttpResponse> Delete(string endpoint)
    {
        return Send(HttpMethod.Delete, endpoint, null, CancellationToken.None);
    }

    public Task<NHttpResponse> Delete(string endpoint, object payload, CancellationToken cancellationToken = default)
    {
        return Send(HttpMethod.Delete, endpoint, payload.ToJson(), cancellationToken);
    }

    public Task<NHttpResponse> Post(string endpoint, object? payload, CancellationToken cancellationToken = default)
    {
        return Send(HttpMethod.Post, endpoint, payload?.ToJson(), cancellationToken);
    }

    public Task<NHttpResponse> Patch(string endpoint, object? payload, CancellationToken cancellationToken = default)
    {
        return Send(HttpMethod.Patch, endpoint, payload?.ToJson(), cancellationToken);
    }

    public Task<NHttpResponse> PostContent(
        string endpoint,
        object payload,
        CancellationToken cancellationToken = default
    )
    {
        return Send(HttpMethod.Post, endpoint, payload.ToJson(), cancellationToken);
    }

    /// <summary>Gets an endpoint that answers with its own JSON. The response is returned exactly as received.</summary>
    public Task<NHttpResponse> GetJson(string endpoint, CancellationToken cancellationToken = default)
    {
        return Send(HttpMethod.Get, endpoint, null, cancellationToken);
    }

    /// <summary>Posts an optional JSON body to an endpoint. The response is returned exactly as received.</summary>
    public Task<NHttpResponse> PostJson(
        string endpoint,
        string? json = null,
        CancellationToken cancellationToken = default
    )
    {
        return Send(HttpMethod.Post, endpoint, json, cancellationToken);
    }

    /// <summary>Patches an endpoint with a JSON body. The response is returned exactly as received.</summary>
    public Task<NHttpResponse> PatchJson(string endpoint, string json, CancellationToken cancellationToken = default)
    {
        return Send(HttpMethod.Patch, endpoint, json, cancellationToken);
    }

    /// <summary>Deletes an endpoint. The response is returned exactly as received.</summary>
    public Task<NHttpResponse> DeleteJson(string endpoint, CancellationToken cancellationToken = default)
    {
        return Send(HttpMethod.Delete, endpoint, null, cancellationToken);
    }

    async Task<NHttpResponse> Send(
        HttpMethod method,
        string endpoint,
        string? json,
        CancellationToken cancellationToken
    )
    {
        var url = BuildUrl(endpoint);

        try
        {
            using var request = new HttpRequestMessage(method, url);
            request.Headers.Add(ClientIdentityHeaders.CLIENT_ID, _identity.Id);
            if (json != null)
            {
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            return new NHttpResponse(
                $"{method} {url}",
                response.StatusCode,
                content,
                response.Content.Headers.ContentType?.MediaType,
                ResolveFileName(response.Content.Headers.ContentDisposition)
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during {Method} request to {Url}", method, url);
            throw;
        }
    }

    Uri BuildUrl(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(_baseUrl))
        {
            throw new InvalidOperationException("NHttpSettings.Url is required to send HTTP requests.");
        }

        return new Uri($"{HttpHelper.NormalizeUri(_baseUrl)}/{HttpHelper.NormalizeUri(endpoint)}");
    }

    static string? ResolveFileName(ContentDispositionHeaderValue? contentDisposition)
    {
        var fileName = contentDisposition?.FileNameStar ?? contentDisposition?.FileName;
        return string.IsNullOrWhiteSpace(fileName) ? null : fileName.Trim('"');
    }
}
