using System.Net;

namespace NC.Server.UiClient;

// Tells the client which environment it runs in, through a meta tag its start script reads.
internal static class ClientEnvironmentMeta
{
    const string HEAD = "<head>";

    public static string Insert(string html, string? environment)
    {
        var head = html.IndexOf(HEAD, StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(environment) || head < 0)
        {
            return html;
        }

        var meta = $"<meta name=\"client-environment\" content=\"{WebUtility.HtmlEncode(environment)}\" />";
        return html.Insert(head + HEAD.Length, meta);
    }
}
