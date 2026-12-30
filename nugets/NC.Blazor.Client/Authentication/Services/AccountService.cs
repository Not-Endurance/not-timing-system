using NC.Application.HTTP;
using NC.Blazor.Client.Authentication.Interface;
using NC.Blazor.Client.Authentication.Models;
using NC.Serialization.JSON;

namespace NC.Blazor.Client.Authentication.Services;

internal sealed class AccountService : IAccountService
{
    const string SIGN_IN_CODE = "sign-in/code";
    const string SIGN_IN_VERIFY = "sign-in/verify";
    const string REGISTER = "register";
    const string SIGN_OUT = "sign-out";

    readonly ApiClient _client;

    public AccountService(ApiClient client)
    {
        _client = client;
    }

    public Task RequestSignInCode(string email)
    {
        return Send(SIGN_IN_CODE, new EmailPayload { Email = email });
    }

    public Task RequestRegistrationCode<TProfile>(RegistrationRequest<TProfile> request)
        where TProfile : class, new()
    {
        return Send(REGISTER, request);
    }

    public Task VerifyCode(string email, string code)
    {
        return Send(SIGN_IN_VERIFY, new VerifyPayload { Email = email, Code = code });
    }

    public Task SignOut()
    {
        return Send(SIGN_OUT, payload: null);
    }

    /// <summary>The account routes answer with their own JSON, or none, so the body is sent and read as it is.</summary>
    async Task Send(string endpoint, object? payload)
    {
        (await _client.PostJson(endpoint, payload?.ToJson())).EnsureSuccess();
    }

    sealed class EmailPayload
    {
        public string Email { get; set; } = string.Empty;
    }

    sealed class VerifyPayload
    {
        public string Email { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }
}
