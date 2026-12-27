using NC.Server.Authentication;
using NoTiming.Api.Application.Account;
using NoTiming.Application.Contracts.Account;

namespace NoTiming.Application.Tests.Account;

public class UserModelsTests
{
    [Fact]
    public void From_WhenReadByJudge_ShouldLoadTheUser()
    {
        var account = new AuthenticatedUser<NoTimingProfile>
        {
            Id = 7,
            Email = "rider@example.com",
            GivenName = "Test",
            Surname = "Rider",
            Roles = ["Official"],
            Profile = new NoTimingProfile { Club = "Test Club" },
        };

        var user = UserModels.From(account).MapToEntity();

        Assert.Equal(7, user.Id);
        Assert.Equal("rider@example.com", user.Email);
        Assert.Equal("Test Rider", user.Name);
        Assert.Equal("Test Club", user.Club);
        Assert.Equal(["Official"], user.Roles);
    }
}
