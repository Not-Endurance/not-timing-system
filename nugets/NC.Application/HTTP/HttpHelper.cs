using System.Net;

namespace NC.Application.HTTP;

public static class HttpHelper
{
    public static string NormalizeUri(string? uri)
    {
        if (uri == null)
        {
            return "";
        }
        if (uri.StartsWith('/'))
        {
            return string.Join("", uri.Skip(1));
        }
        if (uri.EndsWith('/'))
        {
            return string.Join("", uri.SkipLast(1));
        }
        return uri;
    }

    public static string AddQueryString(string endpoint, IReadOnlyDictionary<string, string>? queryParameters)
    {
        if (queryParameters == null || queryParameters.Count == 0)
        {
            return endpoint;
        }

        var separator = endpoint.Contains('?') ? "&" : "?";
        var values = queryParameters.Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}");
        return $"{endpoint}{separator}{string.Join("&", values)}";
    }

    /// <summary>Whether the URL points at the computer that opens it: localhost, a name under it, or a loopback address.</summary>
    public static bool IsLoopbackUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && IsLoopbackHost(uri.Host);
    }

    public static bool IsLoopbackHost(string host)
    {
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
    }
}
