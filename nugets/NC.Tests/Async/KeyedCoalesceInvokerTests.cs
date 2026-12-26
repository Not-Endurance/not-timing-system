using NC.Async;
using Xunit;

namespace NC.Tests.Async;

public sealed class KeyedCoalesceInvokerTests
{
    [Fact]
    public async Task Invoke_WhenKeyIsIdle_ShouldRunTheAction()
    {
        var invoker = new KeyedCoalesceInvoker<int>();
        var ran = false;

        await invoker.Invoke(
            1,
            () =>
            {
                ran = true;
                return Task.CompletedTask;
            }
        );

        Assert.True(ran);
    }

    [Fact]
    public async Task Invoke_WhenSameKeyIsInvokedWhileRunning_ShouldRunOneMoreTime()
    {
        var invoker = new KeyedCoalesceInvoker<int>();
        var runs = 0;
        var release = new TaskCompletionSource();

        var first = invoker.Invoke(
            1,
            async () =>
            {
                runs++;
                await release.Task;
            }
        );
        await invoker.Invoke(
            1,
            () =>
            {
                runs++;
                return Task.CompletedTask;
            }
        );
        release.SetResult();
        await first;

        Assert.Equal(2, runs);
    }

    [Fact]
    public async Task Invoke_WhenAnotherKeyIsInvokedWhileRunning_ShouldRunItWithoutWaiting()
    {
        var invoker = new KeyedCoalesceInvoker<int>();
        var release = new TaskCompletionSource();
        var otherRan = false;

        var first = invoker.Invoke(1, () => release.Task);
        await invoker.Invoke(
            2,
            () =>
            {
                otherRan = true;
                return Task.CompletedTask;
            }
        );
        release.SetResult();
        await first;

        Assert.True(otherRan);
    }
}
