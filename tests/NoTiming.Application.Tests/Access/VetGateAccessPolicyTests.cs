using System.Security.Claims;
using NoTiming.Application.Contracts.Access;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Tests.Access;

public sealed class VetGateAccessPolicyTests
{
    [Theory]
    [InlineData(OfficialRole.Steward, true)]
    [InlineData(OfficialRole.ChiefSteward, true)]
    [InlineData(OfficialRole.GroundJury, true)]
    [InlineData(OfficialRole.GroundJuryPresident, true)]
    [InlineData(OfficialRole.VeterinaryWriter, true)]
    [InlineData(OfficialRole.VeterinaryCommissionMember, false)]
    [InlineData(OfficialRole.VeterinaryCommissionPresident, false)]
    [InlineData(OfficialRole.TechnicalDelegate, false)]
    [InlineData(OfficialRole.ForeignJudge, false)]
    [InlineData(OfficialRole.ForeignVeterinaryDelegate, false)]
    [InlineData(OfficialRole.PresidentTreatingVeterinaryCommission, false)]
    [InlineData(OfficialRole.TreatingVeterinaryCommissionMember, false)]
    [InlineData(OfficialRole.VeterinaryServiceMember, false)]
    public void CanRecord_WhenOfficial_ShouldDependOnTheRole(OfficialRole role, bool expected)
    {
        Assert.Equal(expected, VetGateAccessPolicy.CanRecord(User(), isOperator: false, [role]));
    }

    [Fact]
    public void CanRecord_WhenOneOfSeveralOfficialRolesIsAllowed_ShouldBeTrue()
    {
        Assert.True(
            VetGateAccessPolicy.CanRecord(
                User(),
                isOperator: false,
                [OfficialRole.TechnicalDelegate, OfficialRole.VeterinaryWriter]
            )
        );
    }

    [Fact]
    public void CanRecord_WhenOperator_ShouldBeTrue()
    {
        Assert.True(VetGateAccessPolicy.CanRecord(User(), isOperator: true, []));
    }

    [Theory]
    [InlineData(UserRoles.MANAGER)]
    [InlineData(UserRoles.OWNER)]
    [InlineData(UserRoles.ADMIN)]
    public void CanRecord_WhenAtLeastManager_ShouldBeTrue(string role)
    {
        Assert.True(VetGateAccessPolicy.CanRecord(User(role), isOperator: false, []));
    }

    [Fact]
    public void CanRecord_WhenUserHasNoRole_ShouldBeFalse()
    {
        Assert.False(VetGateAccessPolicy.CanRecord(User(), isOperator: false, []));
    }

    [Fact]
    public void CanRecord_WhenNobodyIsSignedIn_ShouldBeFalse()
    {
        Assert.False(
            VetGateAccessPolicy.CanRecord(new ClaimsPrincipal(), isOperator: true, [OfficialRole.VeterinaryWriter])
        );
    }

    static ClaimsPrincipal User(params string[] roles)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(roles.Select(x => new Claim(ClaimTypes.Role, x)), "Test"));
    }
}
