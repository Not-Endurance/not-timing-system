using NoTiming.Application.Contracts.Access;

namespace NoTiming.Application.Tests.Access;

public sealed class RoleHierarchyTests
{
    [Theory]
    [InlineData(new[] { "Manager", "Admin" }, "Admin")]
    [InlineData(new[] { "Official", "Manager" }, "Manager")]
    [InlineData(new[] { "Official", "admin" }, null)]
    [InlineData(new string[0], null)]
    public void HighestOf_WhenRolesAreMixed_ShouldReturnTheHighestAccessRole(string[] roles, string? expected)
    {
        Assert.Equal(expected, RoleHierarchy.HighestOf(roles));
    }

    [Theory]
    [InlineData("Admin", new[] { "Admin" })]
    [InlineData("Owner", new[] { "Admin", "Owner" })]
    [InlineData("Manager", new[] { "Admin", "Owner", "Manager" })]
    public void AtLeast_WhenRoleIsGiven_ShouldReturnItAndEveryRoleAbove(string role, string[] expected)
    {
        Assert.Equal(expected, RoleHierarchy.AtLeast(role));
    }

    [Theory]
    [InlineData("Admin", new[] { "Owner", "Manager" })]
    [InlineData("Owner", new[] { "Manager" })]
    [InlineData("Manager", new string[0])]
    [InlineData(null, new string[0])]
    public void Below_WhenRoleIsGiven_ShouldReturnOnlyLowerRoles(string? own, string[] expected)
    {
        Assert.Equal(expected, RoleHierarchy.Below(own));
    }

    [Theory]
    [InlineData("Admin", "Admin", false)]
    [InlineData("Admin", "Owner", true)]
    [InlineData("Admin", null, true)]
    [InlineData("Owner", "Admin", false)]
    [InlineData("Owner", "Owner", false)]
    [InlineData("Owner", "Manager", true)]
    [InlineData("Manager", null, false)]
    [InlineData(null, null, false)]
    public void CanChange_WhenComparingRoles_ShouldAllowOnlyPeopleBelow(string? own, string? current, bool expected)
    {
        Assert.Equal(expected, RoleHierarchy.CanChange(own, current));
    }

    [Fact]
    public void Replace_WhenRoleIsGiven_ShouldKeepOtherValuesAndOneAccessRole()
    {
        Assert.Equal(["Official", "Owner"], RoleHierarchy.Replace(["Manager", "Official"], AccessRoles.OWNER));
    }

    [Fact]
    public void Replace_WhenRoleIsNull_ShouldRemoveEveryAccessRole()
    {
        Assert.Equal(["Official"], RoleHierarchy.Replace(["Manager", "Official", "Owner"], null));
    }
}
