using NC.Application.CRUD.Ports;

namespace NC.Application.Retries;

/// <summary>Tells which read failures may pass if the read is tried again.</summary>
public static class TransientReadFailures
{
    /// <summary>
    /// A failure is transient when a later try may succeed: the store did not answer, failed on its side, or refused for
    /// now with a rate limit. A refusal of the request itself, such as a rejected or unauthorized one, is not transient.
    /// </summary>
    public static bool IsTransient(Exception exception)
    {
        return exception is StoreException or RateLimitedException;
    }
}
