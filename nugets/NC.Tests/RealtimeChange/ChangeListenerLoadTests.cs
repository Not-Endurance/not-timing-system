using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using Xunit;

namespace NC.Tests.RealtimeChange;

public sealed class ChangeListenerLoadTests
{
    [Fact]
    public async Task Reload_ShouldLoadEveryAggregateIntoTheCache()
    {
        var listener = Build(
            () =>
                Task.FromResult<IEnumerable<Thing>>(
                    [new Thing { Id = 1, Name = "a" }, new Thing { Id = 2, Name = "b" }]
                )
        );

        await listener.Reload();

        Assert.Equal(2, listener.Cache.Count);
        Assert.Equal("b", listener.Cache.Find(2)!.Name);
    }

    [Fact]
    public async Task Reload_WhileOneIsRunning_ShouldShareIt()
    {
        var calls = 0;
        var gate = new TaskCompletionSource<IEnumerable<Thing>>();
        var listener = Build(() =>
        {
            calls++;
            return gate.Task;
        });

        var first = listener.Reload();
        var second = listener.Reload();
        gate.SetResult([new Thing { Id = 1, Name = "a" }]);
        await Task.WhenAll(first, second);

        Assert.Equal(1, calls);
        Assert.Single(listener.Cache);
    }

    [Fact]
    public async Task Reset_ShouldEmptyTheCache_AndTheNextReloadShouldReadAgain()
    {
        var calls = 0;
        var listener = Build(() =>
        {
            calls++;
            return Task.FromResult<IEnumerable<Thing>>([new Thing { Id = 1, Name = "a" }]);
        });
        await listener.Reload();

        listener.Reset();
        Assert.Empty(listener.Cache);

        await listener.Reload();
        Assert.Equal(2, calls);
        Assert.Single(listener.Cache);
    }

    [Fact]
    public async Task Reload_WhenAChangeLandsDuringTheLoad_ShouldReadAgain()
    {
        var calls = 0;
        var gate = new TaskCompletionSource<IEnumerable<Thing>>();
        var listener = new ChangeListener<Thing>(
            _ => Task.FromResult<Thing?>(new Thing { Id = 7, Name = "fetched" }),
            Retry(),
            () =>
            {
                calls++;
                return calls == 1
                    ? gate.Task
                    : Task.FromResult<IEnumerable<Thing>>([new Thing { Id = 7, Name = "reloaded" }]);
            }
        );

        var reload = listener.Reload();
        await listener.Handle(Notice(7), isRemote: true);
        gate.SetResult([new Thing { Id = 7, Name = "stale" }]);
        await reload;

        Assert.Equal(2, calls);
        Assert.Equal("reloaded", listener.Cache.Find(7)!.Name);
    }

    static ChangeListener<Thing> Build(Func<Task<IEnumerable<Thing>>> loadAll)
    {
        return new ChangeListener<Thing>(_ => Task.FromResult<Thing?>(null), Retry(), loadAll);
    }

    static TransientRetry Retry()
    {
        return new TransientRetry([TimeSpan.Zero], TransientReadFailures.IsTransient, (_, _) => Task.CompletedTask);
    }

    static ChangeNotice Notice(int id)
    {
        return new ChangeNotice
        {
            Id = id,
            Kind = nameof(Thing),
            WriterId = "another-client",
        };
    }
}
