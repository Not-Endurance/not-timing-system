using NC.Application.HTTP;
using NC.Injection;
using NC.Serialization.JSON;
using NoTiming.Judge.Contracts.Features.Account;

namespace NoTiming.Judge.Features.Account;

public sealed class AccountService : IAccountService, IScoped, IDisposable
{
    const string SIGN_IN_CODE = "sign-in/code";
    const string SIGN_IN_VERIFY = "sign-in/verify";
    const string SIGN_OUT = "sign-out";

    readonly ApiClient _client;
    readonly AccountSession _session;

    public AccountService(ApiClient client, AccountSession session)
    {
        _client = client;
        _session = session;
        _session.Changed += HandleSessionChanged;
    }

    public event Action? Changed;

    public bool IsSignedIn => _session.Cookie != null;

    public Task Restore()
    {
        return _session.Restore();
    }

    public Task RequestCode(string email)
    {
        return Send(SIGN_IN_CODE, new CodeRequest { Email = email });
    }

    public Task VerifyCode(string email, string code)
    {
        return Send(SIGN_IN_VERIFY, new CodeVerification { Email = email, Code = code });
    }

    public async Task SignOut()
    {
        var cookie = _session.Cookie;
        if (cookie == null)
        {
            return;
        }

        await Send(SIGN_OUT, payload: null);
        // The server's answer removes the cookie. This covers an answer without one, so signing out always signs out.
        await _session.End(cookie);
    }

    public void Dispose()
    {
        _session.Changed -= HandleSessionChanged;
    }

    void HandleSessionChanged()
    {
        Changed?.Invoke();
    }

    async Task Send(string endpoint, object? payload)
    {
        (await _client.PostJson(endpoint, payload?.ToJson())).EnsureSuccess();
    }

    sealed class CodeRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    sealed class CodeVerification
    {
        public string Email { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }
}
