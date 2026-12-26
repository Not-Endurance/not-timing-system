using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using Xunit;

namespace NC.Tests.RealtimeChange;

public sealed class ChangeTrackingRepositoryTests
{
    [Fact]
    public async Task Update_ShouldWriteThroughAndCacheTheItemWithoutReading()
    {
        var inner = new FakeRepository();
        var (repository, listener) = Build(inner);

        await repository.Update(new Thing { Id = 7, Name = "updated" });

        Assert.Equal(new[] { "Update" }, inner.Writes);
        Assert.Equal("updated", listener.Cache.Single().Name);
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task Update_WhenAnotherClientChangesTheItemDuringTheWrite_ShouldReadItAgain()
    {
        var inner = new FakeRepository();
        var (repository, listener) = Build(inner);
        var release = new TaskCompletionSource();
        inner.OnWrite = () => release.Task;
        inner.OnRead = _ =>
            Task.FromResult<Thing?>(new Thing { Id = 7, Name = "updated, then changed by another client" });

        var write = repository.Update(new Thing { Id = 7, Name = "updated" });
        await listener.Handle(Notice(7), isRemote: true);
        release.SetResult();
        await write;

        Assert.Equal("updated, then changed by another client", listener.Cache.Single().Name);
        Assert.Equal(2, inner.Reads.Count);
    }

    [Fact]
    public async Task Delete_ShouldWriteThroughAndRemoveTheItem()
    {
        var inner = new FakeRepository();
        var (repository, listener) = Build(inner);
        await repository.Update(new Thing { Id = 7 });

        await repository.Delete(new Thing { Id = 7 });

        Assert.Equal(new[] { "Update", "Delete" }, inner.Writes);
        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task DeleteMany_ShouldRemoveEachDeletedItem()
    {
        var inner = new FakeRepository();
        var (repository, listener) = Build(inner);
        foreach (var id in new[] { 1, 2, 3 })
        {
            await repository.Update(new Thing { Id = id });
        }

        await repository.DeleteMany(
            new[]
            {
                new Thing { Id = 1 },
                new Thing { Id = 2 },
            }
        );

        Assert.Equal(new[] { 3 }, listener.Cache.Select(x => x.Id));
    }

    [Fact]
    public async Task DeleteMany_WithFilter_ShouldRemoveTheMatchingItems()
    {
        var inner = new FakeRepository();
        inner.Stored.Add(new Thing { Id = 1, Name = "keep" });
        inner.Stored.Add(new Thing { Id = 2, Name = "drop" });
        var (repository, listener) = Build(inner);
        await repository.Update(new Thing { Id = 1, Name = "keep" });
        await repository.Update(new Thing { Id = 2, Name = "drop" });

        await repository.DeleteMany(t => t.Name == "drop");

        Assert.Equal(new[] { 1 }, listener.Cache.Select(x => x.Id));
    }

    [Fact]
    public async Task Create_ShouldWriteThroughWithoutCachingTheItem()
    {
        var inner = new FakeRepository();
        var (repository, listener) = Build(inner);

        await repository.Create(new Thing { Name = "new" });

        Assert.Equal(new[] { "Create" }, inner.Writes);
        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task Read_ShouldPassThroughWithoutTouchingTheCache()
    {
        var inner = new FakeRepository { OnRead = _ => Task.FromResult<Thing?>(new Thing { Id = 7 }) };
        var (repository, listener) = Build(inner);

        var read = await repository.Read(7);

        Assert.Equal(7, read!.Id);
        Assert.Empty(listener.Cache);
    }

    static (ChangeTrackingRepository<Thing> Repository, ChangeListener<Thing> Listener) Build(FakeRepository inner)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        var listener = new ChangeListener<Thing>(inner.Read, retry);
        return (new ChangeTrackingRepository<Thing>(inner, listener), listener);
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
