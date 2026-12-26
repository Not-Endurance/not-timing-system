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
