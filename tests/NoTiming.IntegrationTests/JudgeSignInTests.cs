using NC.Application.CRUD.Ports;
using NC.Blazor.Client.Authentication.Interface;
using NoTiming.Domain.Setup.Aggregates;
using NoTiming.IntegrationTests.Authentication.Harness;
using NoTiming.IntegrationTests.Drivers;
using NoTiming.IntegrationTests.Infrastructure;

namespace NoTiming.IntegrationTests;

/// <summary>A person signs in to Judge with an emailed code, stays signed in, and is asked again when the session ends.</summary>
public sealed class JudgeSignInTests : IClassFixture<NoTimingIntegrationFixture>
{
    readonly NoTimingIntegrationFixture _fixture;

    public JudgeSignInTests(NoTimingIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task VerifyCode_WhenCodeIsRight_ShouldSignInAndKeepTheSession()
    {
        var email = await SeedManager("judge-sign-in");
        await using var judge = new JudgeDriver(_fixture.NoTimingBaseUrl);
        var account = judge.GetRequiredService<IAccountService>();
        var session = judge.GetRequiredService<IStoredSession>();
        Assert.False(session.IsSignedIn);

        await SignIn(account, email);

        Assert.True(session.IsSignedIn);
        Assert.Empty(await judge.GetRequiredService<IRepository<ConfigureEvent>>().ReadMany());

        var kept = await judge.GetRequiredService<ISessionStorage>().Read();
        await using var restarted = new JudgeDriver(_fixture.NoTimingBaseUrl, kept);
        await restarted.Start();
        Assert.True(restarted.GetRequiredService<IStoredSession>().IsSignedIn);
        Assert.Empty(await restarted.GetRequiredService<IRepository<ConfigureEvent>>().ReadMany());
    }

    [Fact]
    public async Task VerifyCode_WhenCodeIsWrong_ShouldStaySignedOut()
    {
        await using var judge = new JudgeDriver(_fixture.NoTimingBaseUrl);
        var account = judge.GetRequiredService<IAccountService>();
        var session = judge.GetRequiredService<IStoredSession>();

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => account.VerifyCode(AccountTestData.Address("judge-wrong-code"), "000000")
        );

        Assert.False(session.IsSignedIn);
    }

    [Fact]
    public async Task SignOut_WhenSignedIn_ShouldForgetTheSession()
    {
        var email = await SeedManager("judge-sign-out");
        await using var judge = new JudgeDriver(_fixture.NoTimingBaseUrl);
        var account = judge.GetRequiredService<IAccountService>();
        var session = judge.GetRequiredService<IStoredSession>();
        await SignIn(account, email);
        var changes = 0;
        session.Changed += () => changes++;

        await account.SignOut();

        Assert.False(session.IsSignedIn);
        Assert.Equal(1, changes);
        Assert.Null(await judge.GetRequiredService<ISessionStorage>().Read());
    }

    [Fact]
    public async Task Request_WhenServerNoLongerAcceptsTheSession_ShouldSignOut()
    {
        await using var judge = new JudgeDriver(_fixture.NoTimingBaseUrl, "__Host-session=ended");
        var session = judge.GetRequiredService<IStoredSession>();
        await session.Restore();
        Assert.True(session.IsSignedIn);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => judge.GetRequiredService<IRepository<ConfigureEvent>>().ReadMany()
        );

        Assert.False(session.IsSignedIn);
        Assert.Null(await judge.GetRequiredService<ISessionStorage>().Read());
    }

    async Task<string> SeedManager(string purpose)
    {
        var email = AccountTestData.Address(purpose);
        await new MongoAccess(_fixture.MongoConnectionString).SeedUserAsync(
            AccountTestData.NewId(),
            email,
            proved: false,
            ["Manager"]
        );
        return email;
    }

    async Task SignIn(IAccountService account, string email)
    {
        await account.RequestSignInCode(email);
        var mongo = new MongoAccess(_fixture.MongoConnectionString);
        await account.VerifyCode(email, await mongo.WaitForCodeAsync(email, AccountTestData.CodeTimeout));
    }
}
