using Microsoft.Extensions.Logging;
using NC.Injection;

namespace NoTiming.Judge.Features.Account;

/// <summary>
/// The session cookie of the person signed in, as a Cookie header sends it: name and value. The REST requests and
/// the hub connection read it from here. There is one for the app, so a reload of the page keeps the person signed in.
/// </summary>
public sealed class AccountSession : ISingleton
{
    readonly ISessionStorage _storage;
    readonly ILogger<AccountSession> _logger;
    readonly object _lock = new();
    string? _cookie;

    public AccountSession(ISessionStorage storage, ILogger<AccountSession> logger)
    {
        _storage = storage;
        _logger = logger;
    }

    public event Action? Changed;

    public string? Cookie
    {
        get
        {
            lock (_lock)
            {
                return _cookie;
            }
        }
    }

    public async Task Restore()
    {
        if (Cookie != null)
        {
            return;
        }

        string? stored;
        try
        {
            stored = await _storage.Read();
        }
        catch (Exception ex)
        {
            // A stored session that can't be read means signing in again, not an app that can't start.
            _logger.LogWarning(ex, "The stored session could not be read.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(stored))
        {
            Set(stored);
        }
    }

    public async Task Start(string cookie)
    {
        if (Cookie == cookie)
        {
            return;
        }

        Set(cookie);
        try
        {
            await _storage.Save(cookie);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "The session could not be stored. It lasts until the app closes.");
        }
    }

    /// <summary>Ends the given session. A late answer about an earlier session doesn't end the one that replaced it.</summary>
    public async Task End(string cookie)
    {
        lock (_lock)
        {
            if (_cookie != cookie)
            {
                return;
            }

            _cookie = null;
        }

        try
        {
            await _storage.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "The stored session could not be removed.");
        }

        Changed?.Invoke();
    }

    void Set(string cookie)
    {
        lock (_lock)
        {
            _cookie = cookie;
        }

        Changed?.Invoke();
    }
}
