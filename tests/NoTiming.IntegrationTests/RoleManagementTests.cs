using System.Net;
using System.Text;
using NC.Serialization.JSON;
using NC.Structures;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Access.Models;
using NoTiming.Application.Contracts.Setup.Models;
using NoTiming.IntegrationTests.Authentication.Harness;
using NoTiming.IntegrationTests.Infrastructure;

namespace NoTiming.IntegrationTests;

/// <summary>Who may see and change access roles, over the real routes and database.</summary>
public sealed class RoleManagementTests : IClassFixture<NoTimingIntegrationFixture>
{
    readonly NoTimingIntegrationFixture _fixture;

    public RoleManagementTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    MongoAccess Mongo => new(_fixture.MongoConnectionString);

    [Fact]
    public async Task Request_WhenNotAnOwnerOrAdmin_ShouldBeRefused()
    {
        var manager = await _fixture.SignInManagerAsync();
        var (visitor, visitorId, _) = await SignIn("visitor");

        Assert.Equal(HttpStatusCode.Unauthorized, await Send("GET", "api/roles", cookie: null));
        foreach (var cookie in new[] { manager, visitor })
        {
            Assert.Equal(HttpStatusCode.Forbidden, await Send("GET", "api/roles", cookie));
            Assert.Equal(HttpStatusCode.Forbidden, await Send("GET", "api/roles/search?email=a", cookie));
            Assert.Equal(HttpStatusCode.Forbidden, await Assign(cookie, visitorId, AccessRoles.MANAGER));
        }
    }

    [Fact]
    public async Task Assign_WhenAdminMakesAnOwner_ShouldLetThemMakeManagersAtOnce()
    {
        var (admin, _, _) = await SignIn("admin", AccessRoles.ADMIN);
        var (owner, ownerId, ownerEmail) = await SignIn("owner");
        var (manager, managerId, managerEmail) = await SignIn("newmanager");

        Assert.Equal(ownerId, Assert.Single(await Read($"api/roles/search?email={ownerEmail}", admin)).Id);
        Assert.Equal(HttpStatusCode.OK, await Assign(admin, ownerId, AccessRoles.OWNER));

        // The sessions stay open: each request reads the roles again.
        Assert.Equal(HttpStatusCode.Forbidden, await CreateClub(manager, 31001));
        Assert.Equal(HttpStatusCode.OK, await Assign(owner, managerId, AccessRoles.MANAGER));
        Assert.Equal(HttpStatusCode.OK, await CreateClub(manager, 31001));

        var holders = await Read("api/roles", owner);
        Assert.Equal(AccessRoles.OWNER, holders.Single(x => x.Email == ownerEmail).Role);
        Assert.Equal(AccessRoles.MANAGER, holders.Single(x => x.Email == managerEmail).Role);

        Assert.Equal(HttpStatusCode.OK, await Assign(owner, managerId, role: null));
        Assert.Equal(HttpStatusCode.Forbidden, await CreateClub(manager, 31002));
        Assert.DoesNotContain(await Read("api/roles", owner), x => x.Id == managerId);
    }

    [Fact]
    public async Task Assign_WhenRoleOrPersonIsNotBelow_ShouldBeForbidden()
    {
        var (admin, adminId, _) = await SignIn("topadmin", AccessRoles.ADMIN);
        var (owner, ownerId, _) = await SignIn("topowner", AccessRoles.OWNER);
        var (_, personId, _) = await SignIn("person");

        Assert.Equal(HttpStatusCode.Forbidden, await Assign(admin, personId, AccessRoles.ADMIN));
        Assert.Equal(HttpStatusCode.Forbidden, await Assign(admin, adminId, role: null));
        Assert.Equal(HttpStatusCode.Forbidden, await Assign(owner, personId, AccessRoles.OWNER));
        Assert.Equal(HttpStatusCode.Forbidden, await Assign(owner, ownerId, AccessRoles.MANAGER));
        Assert.Equal(HttpStatusCode.Forbidden, await Assign(owner, adminId, role: null));
        Assert.Equal(HttpStatusCode.NotFound, await Assign(admin, int.MaxValue, AccessRoles.OWNER));
    }

    [Theory]
    [InlineData(AccessRoles.OWNER)]
    [InlineData(AccessRoles.ADMIN)]
    public async Task Request_WhenRoleIsAboveManager_ShouldAllowWhatAManagerMay(string role)
    {
        var (cookie, _, _) = await SignIn($"above{role.ToLowerInvariant()}", role);

        Assert.Equal(HttpStatusCode.OK, await CreateClub(cookie, role == AccessRoles.OWNER ? 31003 : 31004));
        Assert.Equal(HttpStatusCode.OK, await Send("GET", "api/users", cookie));
        Assert.Equal(
            HttpStatusCode.OK,
            await Send("POST", "event-bus/judge/negotiate?connectionGroup=1", cookie)
        );
    }

    /// <summary>A person with the role on their row before they first sign in, as an admin is set up.</summary>
    async Task<(string Cookie, int UserId, string Email)> SignIn(string purpose, string? role = null)
    {
        var email = AccountTestData.Address(purpose);
        if (role != null)
        {
            await Mongo.SeedUserAsync(AccountTestData.NewId(), email, proved: false, [role]);
        }

        var cookie = await _fixture.SignInAsync(new IntegrationUser(email, purpose, purpose));
        return (cookie, await Mongo.UserIdByEmailAsync(email), email);
    }

    Task<HttpStatusCode> Assign(string cookie, int userId, string? role)
    {
        return Send("PATCH", $"api/roles/{userId}", cookie, new RoleChangeModel { Role = role });
    }

    Task<HttpStatusCode> CreateClub(string cookie, int id)
    {
        return Send("POST", "api/clubs", cookie, new ClubModel { Id = id, Name = $"Club {id}" });
    }

    async Task<PersonRoleModel[]> Read(string route, string cookie)
    {
        using var http = new HttpClient { BaseAddress = _fixture.NoTimingBaseUrl };
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Add("Cookie", cookie);
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).FromJson<Result<PersonRoleModel[]>>().Data!;
    }

    async Task<HttpStatusCode> Send(string method, string route, string? cookie, object? payload = null)
    {
        using var http = new HttpClient { BaseAddress = _fixture.NoTimingBaseUrl };
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        if (payload != null)
        {
            request.Content = new StringContent(payload.ToJson(), Encoding.UTF8, "application/json");
        }

        if (cookie != null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        request.Headers.Add("X-NTS-Request", "1");
        using var response = await http.SendAsync(request);
        return response.StatusCode;
    }
}
