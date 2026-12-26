using MongoDB.Bson;
using NC.Server.Authentication.Identity;
using NC.Server.Tests.Authentication.Fakes;
using Xunit;

namespace NC.Server.Tests.Authentication.Identity;

public sealed class UserDirectoryTests
{
    [Fact]
    public async Task ReadAll_WhenOneProfileIsMalformed_ShouldReturnEveryUser()
    {
        var directory = new UserDirectory<TestProfile>(
            new FakeIdentityUsers(
                IdentityUser(1, "ana@example.test", new BsonDocument { ["club"] = "SC Ruse" }),
                IdentityUser(2, "boris@example.test", new BsonDocument { ["club"] = 5 }),
                IdentityUser(3, "petra@example.test", new BsonString("not a profile"))
            )
        );

        var users = await directory.ReadAll();

        Assert.Equal(3, users.Count);
        Assert.Equal("SC Ruse", users.Single(x => x.Id == 1).Profile.Club);
        Assert.Equal("boris@example.test", users.Single(x => x.Id == 2).Email);
        Assert.Null(users.Single(x => x.Id == 2).Profile.Club);
        Assert.Null(users.Single(x => x.Id == 3).Profile.Club);
    }

    static IdentityUserDocument IdentityUser(int id, string email, BsonValue profile)
    {
        return new IdentityUserDocument
        {
            Id = id,
            Email = email,
            Profile = profile,
        };
    }
}
