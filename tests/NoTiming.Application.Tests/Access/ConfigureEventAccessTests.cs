using System.Security.Claims;
using NoTiming.Application.Contracts.Access;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Setup.Aggregates;
using NoTiming.Domain.Setup.Aggregates.ConfigureEvents;

namespace NoTiming.Application.Tests.Access;

public sealed class ConfigureEventAccessTests
{
    const int OPERATOR_ID = 7;

    [Theory]
    [InlineData(OPERATOR_ID, null)]
    [InlineData(8, "Manager")]
    [InlineData(8, "Owner")]
    [InlineData(8, "Admin")]
    public void CanOperate_WhenListedOrAtLeastManager_ShouldBeTrue(int userId, string? role)
    {
        Assert.True(ConfigureEventAccess.CanOperate(User(userId, role), Setup()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Official")]
    public void CanOperate_WhenNeitherListedNorManager_ShouldBeFalse(string? role)
    {
        Assert.False(ConfigureEventAccess.CanOperate(User(8, role), Setup()));
    }

    [Fact]
    public void CanOperate_WhenNobodyIsSignedIn_ShouldBeFalse()
    {
        Assert.False(ConfigureEventAccess.CanOperate(new ClaimsPrincipal(), Setup()));
    }

    static ClaimsPrincipal User(int id, string? role)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, id.ToString()) };
        if (role != null)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    static ConfigureEvent Setup()
    {
        var user = new User("ana@example.test", "Ana", [], OPERATOR_ID);
        var country = new Country(1, "Bulgaria", "BG", null, null);
        return new ConfigureEvent("Show", "Sofia", country, null, [], [], [], [], 1, [new Operator(user)]);
    }
}
