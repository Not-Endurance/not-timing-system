namespace NC.Application.Retries;

/// <summary>
/// Runs an operation and, while it fails with a transient error, waits for the next delay and tries again. Gives up
/// with the last error once the delays are used up.
/// </summary>
public sealed class TransientRetry
{
    readonly IReadOnlyList<TimeSpan> _delays;
    readonly Func<Exception, bool> _isTransient;
    readonly Func<TimeSpan, CancellationToken, Task> _wait;

    public TransientRetry(
        IReadOnlyList<TimeSpan> delays,
        Func<Exception, bool> isTransient,
        Func<TimeSpan, CancellationToken, Task>? wait = null
    )
    {
        _delays = delays;
        _isTransient = isTransient;
        _wait = wait ?? ((delay, cancellationToken) => Task.Delay(delay, cancellationToken));
    }

    public async Task<T> Run<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (Exception exception) when (attempt < _delays.Count && _isTransient(exception))
            {
                await _wait(_delays[attempt], cancellationToken);
            }
        }
    }
}
