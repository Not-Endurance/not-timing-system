using System.Net;

namespace NoTiming.Judge.Features.Account;

/// <summary>
/// Does for Judge what a browser does for the Ui: sends the session cookie with every request, and keeps the one the server
/// sets at sign-in. It also adds the header the server requires on writes. A 401 to a request that carried the cookie means
/// that the server no longer accepts the session, so the session ends and Judge asks the person to sign in.
/// </summary>
public sealed class AccountSessionHandler : DelegatingHandler
{
    const string REQUEST_HEADER = "X-NTS-Request";
    const string SESSION_COOKIE_PREFIX = "__Host-session=";

    readonly AccountSession _session;

    public AccountSessionHandler(AccountSession session)
    {
        _session = session;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var sent = _session.Cookie;
        if (sent != null)
        {
            request.Headers.TryAddWithoutValidation("Cookie", sent);
        }

        if (request.Method != HttpMethod.Get)
        {
            request.Headers.TryAddWithoutValidation(REQUEST_HEADER, "1");
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && sent != null)
        {
            await _session.End(sent);
            return response;
        }

        var received = ReadSessionCookie(response);
        if (received == SESSION_COOKIE_PREFIX)
        {
            // An empty value is how the server removes the cookie at sign-out.
            if (sent != null)
            {
                await _session.End(sent);
            }
        }
        else if (received != null)
        {
            await _session.Start(received);
        }

        return response;
    }

    static string? ReadSessionCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return null;
        }

        return cookies
            .Select(x => x.Split(';')[0])
            .LastOrDefault(x => x.StartsWith(SESSION_COOKIE_PREFIX, StringComparison.Ordinal));
    }
}
