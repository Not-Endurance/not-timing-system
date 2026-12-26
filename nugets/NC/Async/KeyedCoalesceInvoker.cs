using System.Collections.Concurrent;

namespace NC.Async;

/// <summary>
/// Runs one action at a time for each key. An invoke for a key that is already running is folded into one more run
/// after it. Its task completes at once, so the caller does not wait for that run.
/// </summary>
public class KeyedCoalesceInvoker<TKey>
    where TKey : notnull
{
    readonly ConcurrentDictionary<TKey, CoalesceInvoker> _invokers = new();

    public Task Invoke(TKey key, Func<Task> action)
    {
        return _invokers.GetOrAdd(key, _ => new CoalesceInvoker()).Invoke(action);
    }
}
