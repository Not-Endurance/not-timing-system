using System.Net;
using NC.Application.CRUD.Ports;
using NC.Application.Retries;
using Xunit;

namespace NC.Tests.Retries;

public sealed class TransientRetryTests
{
    static readonly TimeSpan FIRST = TimeSpan.FromSeconds(5);
    static readonly TimeSpan SECOND = TimeSpan.FromSeconds(15);
    static readonly TimeSpan THIRD = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Run_WhenOperationSucceeds_ShouldReturnItsResult()
    {
        var retry = CreateRetry(out _);

        var result = await retry.Run(() => Task.FromResult(7));

        Assert.Equal(7, result);
    }

    [Fact]
    public async Task Run_WhenFailureIsTransient_ShouldRetryAfterTheFirstDelay()
    {
        var waits = new List<TimeSpan>();
        var retry = CreateRetry(out waits);
        var attempts = 0;

        var result = await retry.Run(() =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new StoreException("connection reset");
            }
            return Task.FromResult(7);
        });

        Assert.Equal(7, result);
        Assert.Equal(new[] { FIRST }, waits);
    }

    [Fact]
    public async Task Run_WhenEveryAttemptFails_ShouldThrowAfterTheLastDelay()
    {
        var waits = new List<TimeSpan>();
        var retry = CreateRetry(out waits);
        var attempts = 0;

        await Assert.ThrowsAsync<StoreException>(
            () =>
                retry.Run<int>(() =>
                {
                    attempts++;
                    throw new StoreException("connection reset");
                })
        );

        Assert.Equal(4, attempts);
        Assert.Equal(new[] { FIRST, SECOND, THIRD }, waits);
    }

    [Fact]
    public async Task Run_WhenFailureIsNotTransient_ShouldThrowWithoutWaiting()
    {
        var waits = new List<TimeSpan>();
        var retry = CreateRetry(out waits);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => retry.Run<int>(() => throw new InvalidOperationException("not found"))
        );

        Assert.Empty(waits);
    }

    [Fact]
    public void IsTransient_WhenTheStoreDidNotAnswer_ShouldBeTrue()
    {
        Assert.True(TransientReadFailures.IsTransient(new StoreException("connection refused")));
    }

    [Fact]
    public void IsTransient_WhenTheStoreFailed_ShouldBeTrue()
    {
        Assert.True(TransientReadFailures.IsTransient(new StoreException("failed", 500)));
    }

    [Fact]
    public void IsTransient_WhenRateLimited_ShouldBeTrue()
    {
        Assert.True(TransientReadFailures.IsTransient(new RateLimitedException("slow down", 429)));
    }

    [Fact]
    public void IsTransient_WhenTheRequestIsRefused_ShouldBeFalse()
    {
        Assert.False(TransientReadFailures.IsTransient(new RefusedException("gone", 404)));
    }

    [Fact]
    public void IsTransient_WhenTheRequestIsRejected_ShouldBeFalse()
    {
        Assert.False(TransientReadFailures.IsTransient(new RequestRejectedException("bad", 400)));
    }

    [Fact]
    public void IsTransient_WhenNotSignedIn_ShouldBeFalse()
    {
        Assert.False(TransientReadFailures.IsTransient(new UnauthorizedException("sign in")));
    }

    [Fact]
    public void IsTransient_WhenOtherException_ShouldBeFalse()
    {
        Assert.False(TransientReadFailures.IsTransient(new InvalidOperationException()));
    }

    static TransientRetry CreateRetry(out List<TimeSpan> waits)
    {
        var recorded = new List<TimeSpan>();
        waits = recorded;
        return new TransientRetry(
            [FIRST, SECOND, THIRD],
            TransientReadFailures.IsTransient,
            (delay, _) =>
            {
                recorded.Add(delay);
                return Task.CompletedTask;
            }
        );
    }
}
