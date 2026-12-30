namespace NoTiming.Judge.Features.Startup;

// Waits for the server to answer. When both apps start together, Judge would otherwise ask for its event before the Shell
// listens, and it asks only once.
public sealed class ServerReadiness
{
    readonly HttpClient _http;
    readonly TimeSpan _retryDelay;

    public ServerReadiness(HttpClient http, TimeSpan retryDelay)
    {
        _http = http;
        _retryDelay = retryDelay;
    }

    // False when the server did not answer in time.
    public async Task<bool> WaitUntilReady(string host, TimeSpan timeout)
    {
        var address = $"{host.TrimEnd('/')}/healthz";
        using var deadline = new CancellationTokenSource(timeout);
        try
        {
            while (!await IsReady(address, deadline.Token))
            {
                await Task.Delay(_retryDelay, deadline.Token);
            }

            return true;
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            return false;
        }
    }

    async Task<bool> IsReady(string address, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.GetAsync(address, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}
