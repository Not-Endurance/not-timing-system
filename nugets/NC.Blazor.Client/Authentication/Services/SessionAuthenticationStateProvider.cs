using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using NC.Application.CRUD.Ports;
using NC.Application.HTTP;
using NC.Serialization.JSON;

namespace NC.Blazor.Client.Authentication.Services;

/// <summary>
/// The signed-in state of the browser, asked of the server. The session cookie is the only credential, so nothing about
/// the signed-in user is kept in browser storage. A 401 from the profile route is the anonymous state.
/// </summary>
public sealed class SessionAuthenticationStateProvider : AuthenticationStateProvider
{
    const string PROFILE_ENDPOINT = "me/profile";

    readonly ApiClient _client;
    Task<AuthenticationState>? _state;

    public SessionAuthenticationStateProvider(ApiClient client)
    {
        _client = client;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return _state ??= LoadAsync();
    }

    async Task<AuthenticationState> LoadAsync()
    {
        try
        {
            var json = (await _client.GetJson(PROFILE_ENDPOINT)).EnsureSuccess().Text;
            var profile = json.FromJson<SessionProfile>();
            return new AuthenticationState(new ClaimsPrincipal(profile.ToIdentity()));
        }
        catch (UnauthorizedException)
        {
            return Anonymous();
        }
        catch
        {
            // A failed request is no answer, so the next caller asks again.
            _state = null;
            throw;
        }
    }

    static AuthenticationState Anonymous()
    {
        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
    }
}

/// <summary>The identity the server returns for the signed-in user.</summary>
public sealed class SessionProfile
{
    public int Id { get; set; }

    public string? Email { get; set; }

    public string? Name { get; set; }

    public string? GivenName { get; set; }

    public string? MiddleName { get; set; }

    public string? Surname { get; set; }

    public string[] Roles { get; set; } = [];

    public ClaimsIdentity ToIdentity()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Id.ToString()),
            new(ClaimTypes.Name, Name ?? Email ?? string.Empty),
        };

        if (GivenName != null)
        {
            claims.Add(new Claim(ClaimTypes.GivenName, GivenName));
        }

        if (Email != null)
        {
            claims.Add(new Claim(ClaimTypes.Email, Email));
        }

        claims.AddRange(Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsIdentity(claims, "NoTimingSession");
    }
}
