using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using NC.Server.Authentication;
using NC.Server.Authentication.Interface;
using NoTiming.Api.Application.Features.ManageUserRoles;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Account;

namespace NoTiming.Application.Tests.Features.ManageUserRoles;

public sealed class UserRoleServiceTests
{
    [Fact]
    public async Task ReadHolders_WhenPeopleHaveRoles_ShouldOrderByRoleThenAddress()
    {
        var service = Service(
            Person(1, "zoe@example.test", "Manager"),
            Person(2, "nobody@example.test"),
            Person(3, "boris@example.test", "Owner"),
            Person(4, "ana@example.test", "Owner"),
            Person(5, "petra@example.test", "Admin", "Manager")
        );

        var holders = await service.ReadHolders();

        Assert.Equal([5, 4, 3, 1], holders.Select(x => x.Id));
    }

    [Fact]
    public async Task Search_WhenTermIsPartOfAnAddress_ShouldMatchIgnoringCase()
    {
        var service = Service(Person(1, "Ana@example.test"), Person(2, "boris@example.test"));

        var found = await service.Search(" aNA@ ");

        Assert.Equal(1, Assert.Single(found).Id);
    }

    [Fact]
    public async Task Search_WhenTermIsBlank_ShouldFindNobody()
    {
        Assert.Empty(await Service(Person(1, "ana@example.test")).Search(" "));
    }

    [Fact]
    public async Task Search_WhenAnAddressIsProvedOnOneRow_ShouldLeaveOutItsOtherRows()
    {
        var service = Service(Person(1, "ana@example.test"), Person(2, "ana@example.test", proved: true));

        var found = await service.Search("ana");

        Assert.Equal(2, Assert.Single(found).Id);
    }

    [Fact]
    public async Task Search_WhenManyMatch_ShouldStopAtTheLimit()
    {
        var people = Enumerable
            .Range(1, UserRoleConstants.SEARCH_LIMIT + 5)
            .Select(x => Person(x, $"p{x}@example.test"));

        var found = await Service([.. people]).Search("example");

        Assert.Equal(UserRoleConstants.SEARCH_LIMIT, found.Length);
    }

    [Theory]
    [InlineData("Admin", null, "Owner")]
    [InlineData("Admin", "Owner", "Manager")]
    [InlineData("Admin", "Owner", null)]
    [InlineData("Owner", null, "Manager")]
    [InlineData("Owner", "Manager", null)]
    public async Task Assign_WhenRoleAndPersonAreBelow_ShouldChangeTheRole(string own, string? current, string? next)
    {
        var users = new FakeUsers(Person(1, "ana@example.test", Roles(current)));

        var outcome = await Service(users).Assign(Actor(own), 1, next);

        Assert.Equal(UserRoleChangeOutcome.Changed, outcome);
        Assert.Equal(Roles(next), users.RolesOf(1));
    }

    [Theory]
    [InlineData("Admin", null, "Admin")]
    [InlineData("Admin", "Admin", null)]
    [InlineData("Owner", null, "Owner")]
    [InlineData("Owner", "Owner", "Manager")]
    [InlineData("Owner", "Admin", null)]
    [InlineData("Manager", null, "Manager")]
    [InlineData("Manager", "Manager", null)]
    [InlineData("Admin", null, "Unknown")]
    public async Task Assign_WhenRoleOrPersonIsNotBelow_ShouldRefuse(string own, string? current, string? next)
    {
        var users = new FakeUsers(Person(1, "ana@example.test", Roles(current)));

        var outcome = await Service(users).Assign(Actor(own), 1, next);

        Assert.Equal(UserRoleChangeOutcome.Refused, outcome);
        Assert.Equal(Roles(current), users.RolesOf(1));
    }

    static string[] Roles(string? role)
    {
        return role is null ? [] : [role];
    }

    static ClaimsPrincipal Actor(string role)
    {
        return new ClaimsPrincipal(
            new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "99"), new(ClaimTypes.Role, role)], "test")
        );
    }

    static AuthenticatedUser<NoTimingProfile> Person(int id, string email, params string[] roles)
    {
        return Person(id, email, proved: false, roles);
    }

    static AuthenticatedUser<NoTimingProfile> Person(int id, string email, bool proved, params string[] roles)
    {
        return new AuthenticatedUser<NoTimingProfile>
        {
            Id = id,
            Email = email,
            Roles = roles,
            HasProvedEmail = proved,
        };
    }

    static UserRoleService Service(params AuthenticatedUser<NoTimingProfile>[] people)
    {
        return Service(new FakeUsers(people));
    }

    static UserRoleService Service(FakeUsers users)
    {
        return new UserRoleService(users, NullLogger<UserRoleService>.Instance);
    }

    sealed class FakeUsers : IUserRepository
    {
        readonly AuthenticatedUser<NoTimingProfile>[] _people;
        readonly Dictionary<int, string[]> _roles;

        public FakeUsers(params AuthenticatedUser<NoTimingProfile>[] people)
        {
            _people = people;
            _roles = people.ToDictionary(x => x.Id, x => x.Roles);
        }

        public string[] RolesOf(int id)
        {
            return _roles[id];
        }

        public Task<IReadOnlyList<AuthenticatedUser<TProfile>>> ReadMany<TProfile>(CancellationToken cancellationToken)
            where TProfile : class, new()
        {
            return Task.FromResult((IReadOnlyList<AuthenticatedUser<TProfile>>)(object)_people);
        }

        public Task<UserRoleChangeOutcome> ChangeRoles(
            int userId,
            Func<IReadOnlyCollection<string>, string[]?> change,
            CancellationToken cancellationToken
        )
        {
            if (change(_roles[userId]) is not { } roles)
            {
                return Task.FromResult(UserRoleChangeOutcome.Refused);
            }

            _roles[userId] = roles;
            return Task.FromResult(UserRoleChangeOutcome.Changed);
        }
    }
}
