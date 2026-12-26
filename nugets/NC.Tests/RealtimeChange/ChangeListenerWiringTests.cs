using NC.Application.RealtimeChange;
using NC.Application.RPC.Changes;
using NC.Application.Retries;
using Xunit;

namespace NC.Tests.RealtimeChange;

public sealed class ChangeListenerWiringTests
{
    [Fact]
    public async Task Find_ShouldReturnTheCachedItem_OrNullWhenAbsent()
    {
        var listener = CreateListener(new FakeRepository());
        await listener.Apply(new Thing { Id = 7, Name = "applied" });

        Assert.Equal("applied", listener.Cache.Find(7)?.Name);
        Assert.Null(listener.Cache.Find(8));
    }

    [Fact]
    public async Task Apply_ShouldStoreTheStateWithoutReadingIt()
    {
        var read = new FakeRepository();
        var listener = CreateListener(read);

        await listener.Apply(new Thing { Id = 1, Name = "applied" });

        Assert.Equal("applied", listener.Cache.Single().Name);
        Assert.Empty(read.Reads);
    }

    [Fact]
    public async Task Apply_WhileAFetchIsInFlight_ShouldFetchAgainAfterIt()
    {
        var release = new TaskCompletionSource();
        var reads = 0;
        var read = new FakeRepository
        {
            OnRead = async _ =>
            {
                reads++;
                if (reads == 1)
                {
                    await release.Task;
                    return new Thing { Id = 7, Name = "read before the apply" };
                }
                return new Thing { Id = 7, Name = "read after the apply" };
            },
        };
        var listener = CreateListener(read);

        var fetch = listener.Handle(Notice(7), isRemote: true);
        await listener.Apply(new Thing { Id = 7, Name = "applied" });
        release.SetResult();
        await fetch;

        Assert.Equal(2, reads);
        Assert.Equal("read after the apply", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task Replace_ShouldStoreTheNewStates_AndDropCachedItemsAbsentFromThem()
    {
        var read = new FakeRepository();
        var listener = CreateListener(read);
        await listener.Apply(new Thing { Id = 1, Name = "dropped" });
        await listener.Apply(new Thing { Id = 2, Name = "old" });

        listener.Replace([new Thing { Id = 2, Name = "new" }, new Thing { Id = 3, Name = "added" }]);

        Assert.Null(listener.Cache.Find(1));
        Assert.Equal("new", listener.Cache.Find(2)?.Name);
        Assert.Equal("added", listener.Cache.Find(3)?.Name);
        Assert.Empty(read.Reads);
    }

    static ChangeListener<Thing> CreateListener(FakeRepository read)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        return new ChangeListener<Thing>(read.Read, retry);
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
