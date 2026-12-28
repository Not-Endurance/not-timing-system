using NC.Server.Authentication;
using NC.Server.Authentication.Identity;
using NC.Server.Tests.Authentication.Fakes;
using Xunit;

namespace NC.Server.Tests.Authentication.Identity;

public sealed class UserRolesTests
{
    const int USER_ID = 1;

    readonly FakeIdentityUsers _users = new(new IdentityUserDocument { Id = USER_ID, Roles = ["Reader"] });

    [Fact]
    public async Task Change_WhenRolesAreReturned_ShouldStoreThem()
    {
        var outcome = await new UserRoles(_users).Change(USER_ID, roles => [.. roles, "Writer"]);

        Assert.Equal(RoleChangeOutcome.Changed, outcome);
        Assert.Equal(["Reader", "Writer"], await StoredRoles());
    }

    [Fact]
    public async Task Change_WhenNullIsReturned_ShouldRefuseAndKeepTheRoles()
    {
        var outcome = await new UserRoles(_users).Change(USER_ID, _ => null);

        Assert.Equal(RoleChangeOutcome.Refused, outcome);
        Assert.Equal(["Reader"], await StoredRoles());
    }

    [Fact]
    public async Task Change_WhenUserDoesNotExist_ShouldReportIt()
    {
        var outcome = await new UserRoles(_users).Change(2, _ => ["Writer"]);

        Assert.Equal(RoleChangeOutcome.UserNotFound, outcome);
    }

    [Fact]
    public async Task Change_WhenTheStoreRefuses_ShouldReportAConflict()
    {
        _users.FailUpdates = true;

        var outcome = await new UserRoles(_users).Change(USER_ID, _ => ["Writer"]);

        Assert.Equal(RoleChangeOutcome.Conflict, outcome);
    }

    async Task<string[]> StoredRoles()
    {
        return (await _users.FindByUserId(USER_ID, CancellationToken.None))!.Roles;
    }
}
