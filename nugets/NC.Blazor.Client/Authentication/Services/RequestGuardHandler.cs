namespace NC.Blazor.Client.Authentication.Services;

/// <summary>Adds the header the server's state-change guard requires on every write, so the app's own requests pass it.</summary>
internal sealed class RequestGuardHandler : DelegatingHandler
{
    const string HEADER = "X-NTS-Request";

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        if (request.Method != HttpMethod.Get)
        {
            request.Headers.TryAddWithoutValidation(HEADER, "1");
        }

        return base.SendAsync(request, cancellationToken);
    }
}
