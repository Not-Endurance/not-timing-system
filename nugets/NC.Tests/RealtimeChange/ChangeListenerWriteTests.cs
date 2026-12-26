using NC.Application.CRUD.Ports;
using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using Xunit;

namespace NC.Tests.RealtimeChange;

public sealed class ChangeListenerWriteTests
{
    [Fact]
    public async Task TrackUpdate_ShouldApplyTheWrittenItemWithoutReadingIt()
    {
        var inner = new FakeRepository();
        var listener = Build(inner);
        var item = new Thing { Id = 7, Name = "updated" };

        await listener.TrackUpdate(item, () => inner.Update(item));

        Assert.Equal(new[] { "Update" }, inner.Writes);
        Assert.Equal("updated", listener.Cache.Single().Name);
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task TrackUpdate_WhenAnotherClientChangesTheItemDuringTheWrite_ShouldReadItAgain()
    {
        var inner = new FakeRepository();
        var listener = Build(inner);
        var release = new TaskCompletionSource();
        inner.OnWrite = () => release.Task;
        inner.OnRead = _ =>
            Task.FromResult<Thing?>(new Thing { Id = 7, Name = "updated, then changed by another client" });
        var item = new Thing { Id = 7, Name = "updated" };

        var write = listener.TrackUpdate(item, () => inner.Update(item));
        await listener.Handle(Notice(7), isRemote: true);
        release.SetResult();
        await write;

        Assert.Equal("updated, then changed by another client", listener.Cache.Single().Name);
        Assert.Equal(2, inner.Reads.Count);
    }

    [Fact]
    public async Task TrackDelete_ShouldRemoveTheItemWithoutReadingIt()
    {
        var inner = new FakeRepository();
        var listener = Build(inner);
        listener.Replace([new Thing { Id = 7 }]);

        await listener.TrackDelete([7], () => inner.Delete(new Thing { Id = 7 }));

        Assert.Equal(new[] { "Delete" }, inner.Writes);
        Assert.Empty(listener.Cache);
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task TrackDelete_ShouldRemoveEachDeletedIdAndKeepTheRest()
    {
        var inner = new FakeRepository();
        var listener = Build(inner);
        listener.Replace([new Thing { Id = 1 }, new Thing { Id = 2 }, new Thing { Id = 3 }]);

        await listener.TrackDelete(
            [1, 2],
            () =>
                inner.DeleteMany(
                    new[]
                    {
                        new Thing { Id = 1 },
                        new Thing { Id = 2 },
                    }
                )
        );

        Assert.Equal(new[] { "DeleteMany" }, inner.Writes);
        Assert.Equal(new[] { 3 }, listener.Cache.Select(x => x.Id));
    }

    [Fact]
    public async Task TrackUpdate_WhenTheWriteThrows_ShouldLeaveTheCacheUnchanged()
    {
        var inner = new FakeRepository { OnWrite = () => Task.FromException(new InvalidOperationException("refused")) };
        var listener = Build(inner);
        listener.Replace([new Thing { Id = 7, Name = "current" }]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => listener.TrackUpdate(new Thing { Id = 7, Name = "refused" }, () => inner.Update(new Thing { Id = 7 }))
        );

        Assert.Equal("current", listener.Cache.Single().Name);
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task TrackDelete_WhenTheWriteThrows_ShouldKeepTheCachedItem()
    {
        var inner = new FakeRepository { OnWrite = () => Task.FromException(new InvalidOperationException("refused")) };
        var listener = Build(inner);
        listener.Replace([new Thing { Id = 7 }]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => listener.TrackDelete([7], () => inner.Delete(new Thing { Id = 7 }))
        );

        Assert.Equal(new[] { 7 }, listener.Cache.Select(x => x.Id));
    }

    [Fact]
    public async Task TrackUpdate_WhenTheWriteGetsNoAnswer_ShouldReadTheItemAgain()
    {
        // The write may have been stored before its answer was lost. The notice of a stored write is skipped for a cached
        // item, so the item is read now.
        var inner = new FakeRepository
        {
            OnWrite = () => Task.FromException(new StoreException("The store did not answer in time.")),
            OnRead = _ => Task.FromResult<Thing?>(new Thing { Id = 7, Name = "stored" }),
        };
        var listener = Build(inner);
        listener.Replace([new Thing { Id = 7, Name = "current" }]);

        await Assert.ThrowsAsync<StoreException>(
            () =>
                listener.TrackUpdate(new Thing { Id = 7, Name = "attempted" }, () => inner.Update(new Thing { Id = 7 }))
        );

        Assert.Equal(new[] { 7 }, inner.Reads);
        Assert.Equal("stored", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task TrackWrite_ShouldApplyEachReturnedItemWithoutReadingThem()
    {
        var inner = new FakeRepository();
        var listener = Build(inner);

        var applied = await listener.TrackWrite(
            () =>
                Task.FromResult<IReadOnlyList<Thing>>(
                    [new Thing { Id = 7, Name = "a" }, new Thing { Id = 8, Name = "b" }]
                ),
            items => items
        );

        Assert.Equal(2, applied.Count);
        Assert.Equal(new[] { 7, 8 }, listener.Cache.Select(x => x.Id));
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task TrackWrite_WhenTheWriteGetsNoAnswer_ShouldReloadTheScope()
    {
        // Which items a batch changed is not known when the answer is lost, so the whole scope is loaded again.
        var inner = new FakeRepository();
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        var listener = new ChangeListener<Thing>(
            inner.Read,
            retry,
            () => Task.FromResult<IEnumerable<Thing>>([new Thing { Id = 9, Name = "reloaded" }])
        );
        listener.Replace([new Thing { Id = 7, Name = "current" }]);
        Task<IReadOnlyList<Thing>> Write() =>
            Task.FromException<IReadOnlyList<Thing>>(new StoreException("The store could not be reached."));

        await Assert.ThrowsAsync<StoreException>(() => listener.TrackWrite(Write, items => items));

        Assert.Equal(new[] { 9 }, listener.Cache.Select(x => x.Id));
    }

    static ChangeListener<Thing> Build(FakeRepository inner)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        return new ChangeListener<Thing>(inner.Read, retry);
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
