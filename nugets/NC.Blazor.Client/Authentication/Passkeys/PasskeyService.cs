using System.Text.Json.Nodes;
using NC.Application.HTTP;
using NC.Blazor.Client.Authentication.Models;
using NC.Serialization.JSON;

namespace NC.Blazor.Client.Authentication.Passkeys;

internal sealed class PasskeyService : IPasskeyService
{
    const string SIGN_IN_OPTIONS = "sign-in/passkey/options";
    const string SIGN_IN_VERIFY = "sign-in/passkey/verify";
    const string ENROL_OPTIONS = "me/passkey/options";
    const string PASSKEYS = "me/passkeys";

    readonly ApiClient _client;

    public PasskeyService(ApiClient client)
    {
        _client = client;
    }

    public async Task<string> SignInOptions()
    {
        return (await _client.PostJson(SIGN_IN_OPTIONS)).EnsureSuccess().Text;
    }

    public async Task SignIn(string credentialJson)
    {
        (await _client.PostJson(SIGN_IN_VERIFY, credentialJson)).EnsureSuccess();
    }

    public async Task<string> EnrolOptions()
    {
        return (await _client.PostJson(ENROL_OPTIONS)).EnsureSuccess().Text;
    }

    public async Task Enrol(string credentialJson, string? name)
    {
        var body = new JsonObject { ["name"] = name, ["credential"] = JsonNode.Parse(credentialJson) };
        (await _client.PostJson(PASSKEYS, body.ToJsonString())).EnsureSuccess();
    }

    public async Task<IReadOnlyList<Passkey>> List()
    {
        var json = (await _client.GetJson(PASSKEYS)).EnsureSuccess().Text;
        return json.FromJson<Passkey[]>();
    }

    public async Task Rename(string id, string name)
    {
        (await _client.PatchJson($"{PASSKEYS}/{id}", new { name }.ToJson())).EnsureSuccess();
    }

    public async Task Remove(string id)
    {
        (await _client.DeleteJson($"{PASSKEYS}/{id}")).EnsureSuccess();
    }
}
