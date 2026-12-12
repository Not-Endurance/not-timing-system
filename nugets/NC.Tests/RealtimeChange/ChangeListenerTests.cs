using System.Linq.Expressions;
using System.Net;
using NC.Application.CRUD.Ports;
using NC.Application.RealtimeChange;
using NC.Application.RPC.Changes;
using NC.Application.Retries;
using NC.Structures;
using Xunit;

namespace NC.Tests.RealtimeChange;

public sealed class ChangeListenerTests
{
    [Fact]
    public async Task ApplyWritten_ShouldStoreTheStateWithoutReadingIt()
    {
        var read = new FakeRead();
        var listener = CreateListener(read);

        await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = 1, Name = "written" });

        Assert.Equal("written", listener.Cache.Single().Name);
        Assert.Empty(read.Reads);
    }

    [Fact]
    public async Task ApplyDeleted_ShouldRemoveTheItem()
    {
        var listener = CreateListener(new FakeRead());
        await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = 1 });

        await listener.ApplyDeleted(listener.BeginWrite(), 1);

        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task ApplyWritten_ShouldNotifyCacheSubscribers()
    {
        var listener = CreateListener(new FakeRead());
        var notified = 0;
        listener.Cache.ObservableEvent.Subscribe(() => notified++);

        await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = 1 });

        Assert.Equal(1, notified);
    }

    [Fact]
    public async Task ApplyDeleted_ForAnUncachedId_ShouldNotNotifySubscribers()
    {
        var listener = CreateListener(new FakeRead());
        var notified = 0;
        listener.Cache.ObservableEvent.Subscribe(() => notified++);

        await listener.ApplyDeleted(listener.BeginWrite(), 99);

        Assert.Equal(0, notified);
    }

    [Fact]
    public async Task ApplyWritten_WhenNoRemoteChangeLandedSinceTheWriteBegan_ShouldNotRead()
    {
        var read = new FakeRead();
        var listener = CreateListener(read);

        var ticket = listener.BeginWrite();
        await listener.ApplyWritten(ticket, new Thing { Id = 7, Name = "written" });

        Assert.Empty(read.Reads);
    }

    [Fact]
    public async Task ApplyWritten_WhenRemoteChangeLandedAfterTheWriteBegan_ShouldFetchInsteadOfTrustingTheWrite()
    {
        Thing server = new() { Id = 7, Name = "written" };
        var read = new FakeRead { OnRead = _ => Task.FromResult<Thing?>(server) };
        var listener = CreateListener(read);

        var ticket = listener.BeginWrite();
        server = new Thing { Id = 7, Name = "written, then changed by another client" };
        await listener.Handle(Notice(7), isRemote: true);
        await listener.ApplyWritten(ticket, new Thing { Id = 7, Name = "written" });

        Assert.Equal(2, read.Reads.Count);
        Assert.Equal("written, then changed by another client", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task Handle_WhenRemoteNoticeForThisKind_ShouldFetchAndStoreTheState()
    {
        var read = new FakeRead
        {
            OnRead = _ => Task.FromResult<Thing?>(new Thing { Id = 7, Name = "fetched" }),
        };
        var listener = CreateListener(read);

        await listener.Handle(Notice(7), isRemote: true);

        Assert.Equal(new[] { 7 }, read.Reads);
        Assert.Equal("fetched", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task Handle_WhenNoticeIsOwnWrite_ShouldNotRead()
    {
        var read = new FakeRead();
        var listener = CreateListener(read);

        await listener.Handle(Notice(7), isRemote: false);

        Assert.Empty(read.Reads);
    }

    [Fact]
    public async Task Handle_WhenNoticeIsForAnotherKind_ShouldIgnoreIt()
    {
        var read = new FakeRead();
        var listener = CreateListener(read);

        await listener.Handle(Notice(7, kind: "Other"), isRemote: true);

        Assert.Empty(read.Reads);
    }

    [Fact]
    public async Task Handle_WhenAggregateWasDeleted_ShouldRemoveIt()
    {
        var listener = CreateListener(new FakeRead());
        await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = 7 });

        await listener.Handle(Notice(7), isRemote: true);

        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task Handle_WhenReadFailsTransiently_ShouldRetryAndStoreTheState()
    {
        var attempts = 0;
        var read = new FakeRead
        {
            OnRead = _ =>
            {
                attempts++;
                if (attempts == 1)
                {
                    throw new HttpRequestException("connection reset");
                }
                return Task.FromResult<Thing?>(new Thing { Id = 7, Name = "retried" });
            },
        };
        var listener = CreateListener(read);

        await listener.Handle(Notice(7), isRemote: true);

        Assert.Equal("retried", listener.Cache.Single().Name);
        Assert.Equal(2, read.Reads.Count);
    }

    [Fact]
    public async Task Handle_WhenRetriesRunOut_ShouldRemoveTheStaleStateAndThrow()
    {
        var read = new FakeRead { OnRead = _ => throw new HttpRequestException("server down") };
        var listener = CreateListener(read);
        await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = 7, Name = "stale" });

        await Assert.ThrowsAsync<HttpRequestException>(() => listener.Handle(Notice(7), isRemote: true));

        Assert.Empty(listener.Cache);
        Assert.Equal(4, read.Reads.Count);
    }

    [Fact]
    public async Task Handle_WhenLocalWriteLandsDuringTheFetch_ShouldFetchAgain()
    {
        var release = new TaskCompletionSource();
        var reads = 0;
        var read = new FakeRead
        {
            OnRead = async _ =>
            {
                reads++;
                if (reads == 1)
                {
                    await release.Task;
                    return new Thing { Id = 7, Name = "read before the write" };
                }
                return new Thing { Id = 7, Name = "read after the write" };
            },
        };
        var listener = CreateListener(read);

        var fetch = listener.Handle(Notice(7), isRemote: true);
        await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = 7, Name = "local write" });
        release.SetResult();
        await fetch;

        Assert.Equal(2, reads);
        Assert.Equal("read after the write", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task Handle_WhenNoticesArriveWhileFetching_ShouldFetchOnceMore()
    {
        var release = new TaskCompletionSource();
        var read = new FakeRead
        {
            OnRead = async _ =>
            {
                await release.Task;
                return new Thing { Id = 7 };
            },
        };
        var listener = CreateListener(read);

        var first = listener.Handle(Notice(7), isRemote: true);
        var second = listener.Handle(Notice(7), isRemote: true);
        release.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(2, read.Reads.Count);
    }

    [Fact]
    public async Task Enumerating_WhileAnotherChangeLands_ShouldNotThrow()
    {
        var listener = CreateListener(new FakeRead());
        for (var id = 1; id <= 3; id++)
        {
            await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = id });
        }

        foreach (var item in listener.Cache)
        {
            await listener.ApplyWritten(listener.BeginWrite(), new Thing { Id = item.Id + 10 });
        }

        Assert.Equal(6, listener.Cache.Count);
    }

    static ChangeListener<Thing> CreateListener(FakeRead read)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        return new ChangeListener<Thing>(read, retry);
    }

    static ChangeNotice Notice(int id, string kind = nameof(Thing))
    {
        return new ChangeNotice { Id = id, Kind = kind, WriterId = "another-client" };
    }

    sealed class Thing : IIdentifiable
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    sealed class FakeRead : IRead<Thing>
    {
        public Func<int, Task<Thing?>> OnRead { get; set; } = _ => Task.FromResult<Thing?>(null);
        public List<int> Reads { get; } = [];

        public Task<Thing?> Read(int id)
        {
            Reads.Add(id);
            return OnRead(id);
        }

        public Task<Thing?> Read(Expression<Func<Thing, bool>> filter)
        {
            throw new NotSupportedException();
        }
    }
}
