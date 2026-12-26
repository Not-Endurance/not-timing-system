using System.Net;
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
                throw new HttpRequestException("connection reset");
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

        await Assert.ThrowsAsync<HttpRequestException>(
            () =>
                retry.Run<int>(() =>
                {
                    attempts++;
                    throw new HttpRequestException("connection reset");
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
    public void IsTransient_WhenThereIsNoResponse_ShouldBeTrue()
    {
        Assert.True(TransientReadFailures.IsTransient(new HttpRequestException("connection refused")));
    }

    [Fact]
    public void IsTransient_WhenServerErrors_ShouldBeTrue()
    {
        var exception = new HttpRequestException("failed", null, HttpStatusCode.InternalServerError);

        Assert.True(TransientReadFailures.IsTransient(exception));
    }

    [Fact]
    public void IsTransient_WhenNotFound_ShouldBeFalse()
    {
        var exception = new HttpRequestException("failed", null, HttpStatusCode.NotFound);

        Assert.False(TransientReadFailures.IsTransient(exception));
    }

    [Fact]
    public void IsTransient_WhenRequestTimesOut_ShouldBeTrue()
    {
        var exception = new TaskCanceledException("timed out", new TimeoutException());

        Assert.True(TransientReadFailures.IsTransient(exception));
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
