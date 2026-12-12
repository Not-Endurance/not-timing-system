namespace NC.Application.Retries;

/// <summary>Tells which read failures may pass if the read is tried again.</summary>
public static class TransientReadFailures
{
    /// <summary>
    /// A failure is transient when no response came back (connection or timeout) or the server failed. A refused
    /// request, such as a missing row, is not transient.
    /// </summary>
    public static bool IsTransient(Exception exception)
    {
        return exception switch
        {
            HttpRequestException http => http.StatusCode is null || (int)http.StatusCode.Value >= 500,
            TaskCanceledException { InnerException: TimeoutException } => true,
            _ => false,
        };
    }
}
