using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;

namespace NC.Server.UiClient;

// Keeps a developer's browser on the one local origin the client is used from. localhost and app.localhost reach the same
// server, but they are different origins to a browser.
internal static class LocalOrigin
{
    // The address to send the browser to, or null when the page can be served where it was opened.
    public static string? RedirectFor(HttpRequest request, string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin) || !IsLoopback(request.Host.Host))
        {
            return null;
        }

        var target = origin.TrimEnd('/');
        var current = $"{request.Scheme}://{request.Host.Value}";
        return string.Equals(current, target, StringComparison.OrdinalIgnoreCase)
            ? null
            : target + request.GetEncodedPathAndQuery();
    }

    static bool IsLoopback(string host)
    {
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
    }
}
