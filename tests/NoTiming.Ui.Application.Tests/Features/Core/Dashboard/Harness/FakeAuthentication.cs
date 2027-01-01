using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace NoTiming.Ui.Application.Tests.Features.Core.Dashboard.Harness;

internal sealed class FakeAuthentication : AuthenticationStateProvider
{
    public bool IsUnreachable { get; set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (IsUnreachable)
        {
            throw new HttpRequestException("The server could not be reached.");
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "7")], "test");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }
}
