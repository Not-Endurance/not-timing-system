using NC.Blazor.Client.Authentication.Interface;
using NC.Injection;

namespace NoTiming.Judge.MAUI.Platforms.Windows.Services;

/// <summary>Keeps the session in the platform's secure storage, which encrypts it for the current Windows user.</summary>
public sealed class SecureSessionStorage : ISessionStorage, ISingleton
{
    const string SESSION_KEY = "account.session";

    public Task<string?> Read()
    {
        return SecureStorage.Default.GetAsync(SESSION_KEY);
    }

    public Task Save(string cookie)
    {
        return SecureStorage.Default.SetAsync(SESSION_KEY, cookie);
    }

    public Task Clear()
    {
        SecureStorage.Default.Remove(SESSION_KEY);
        return Task.CompletedTask;
    }
}
