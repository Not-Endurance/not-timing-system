using NC.Application.CRUD.Ports;
using NC.Application.DomainEvents;
using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using NC.Domain;
using NC.Domain.Abstractions;
using Xunit;

namespace NC.Tests.RealtimeChange;

/// <summary>
/// What the listener emits: a <see cref="Changed{T}"/> for each state it stores, dispatched once the cache holds that state.
/// A deletion and a full load emit nothing.
/// </summary>
public sealed class ChangeListenerEventTests
{
    [Fact]
    public async Task TrackUpdate_ShouldEmitTheChangeForTheWrittenState()
    {
        var inner = new FakeRepository();
        var dispatcher = new RecordingDispatcher();
        var listener = Build(inner, dispatcher);
        var item = new Thing { Id = 7, Name = "updated" };

        await listener.TrackUpdate(item, () => inner.Update(item));

        Assert.Equal(new Changed<Thing>(7), Assert.Single(dispatcher.Events));
        Assert.Equal("updated", Assert.Single(dispatcher.StatesSeen));
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task TrackUpdate_WhenTheWriteIsRefused_ShouldNotEmit()
    {
        var inner = new FakeRepository { OnWrite = () => Task.FromException(new InvalidOperationException("refused")) };
        var dispatcher = new RecordingDispatcher();
        var listener = Build(inner, dispatcher, cached: new Thing { Id = 7, Name = "before" });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => listener.TrackUpdate(new Thing { Id = 7, Name = "refused" }, () => inner.Update(new Thing { Id = 7 }))
        );

        Assert.Empty(dispatcher.Events);
    }

    [Fact]
    public async Task Handle_WhenOwnNoticeArrivesBeforeTheWriteReturns_ShouldEmitTheWrittenStateOnce()
    {
        // The notice of a write can reach the client before the write's answer. The cache still holds the state from before
        // the write, so the notice is skipped. The change must be emitted once, from the write, with the written state in the cache.
        var inner = new FakeRepository();
        var dispatcher = new RecordingDispatcher();
        var listener = Build(inner, dispatcher, cached: new Thing { Id = 7, Name = "before" });
        var release = new TaskCompletionSource();
        inner.OnWrite = () => release.Task;
        var item = new Thing { Id = 7, Name = "after" };

        var write = listener.TrackUpdate(item, () => inner.Update(item));
        await listener.Handle(Notice(7, "this-client"), isRemote: false);
        release.SetResult();
        await write;

        Assert.Empty(inner.Reads);
        Assert.Single(dispatcher.Events);
        Assert.Equal("after", Assert.Single(dispatcher.StatesSeen));
    }

    [Fact]
    public async Task TrackWrite_ShouldEmitEachReturnedStateInOrder()
    {
        var inner = new FakeRepository();
        var dispatcher = new RecordingDispatcher();
        var listener = Build(inner, dispatcher);
        Task<IReadOnlyList<Thing>> Write() =>
            Task.FromResult<IReadOnlyList<Thing>>([new Thing { Id = 7, Name = "a" }, new Thing { Id = 8, Name = "b" }]);

        await listener.TrackWrite(Write, items => items);

        Assert.Equal(new[] { new Changed<Thing>(7), new Changed<Thing>(8) }, dispatcher.Events);
        Assert.Equal(new[] { "a", "b" }, dispatcher.StatesSeen);
        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task Handle_RemoteNotice_ShouldEmitTheChangeForTheFetchedState()
    {
        var inner = new FakeRepository
        {
            OnRead = _ => Task.FromResult<Thing?>(new Thing { Id = 7, Name = "fetched" }),
        };
        var dispatcher = new RecordingDispatcher();
        var listener = Build(inner, dispatcher);

        await listener.Handle(Notice(7, "another-client"), isRemote: true);

        Assert.Equal(new Changed<Thing>(7), Assert.Single(dispatcher.Events));
        Assert.Equal("fetched", Assert.Single(dispatcher.StatesSeen));
    }

    [Fact]
    public async Task TrackDelete_ShouldNotEmit()
    {
        var inner = new FakeRepository();
        var dispatcher = new RecordingDispatcher();
        var listener = Build(inner, dispatcher, cached: new Thing { Id = 7 });

        await listener.TrackDelete([7], () => inner.Delete(new Thing { Id = 7 }));

        Assert.Empty(dispatcher.Events);
        Assert.Empty(listener.Cache);
    }

    [Fact]
    public void Replace_ShouldNotEmit()
    {
        var dispatcher = new RecordingDispatcher();
        var listener = Build(new FakeRepository(), dispatcher);

        listener.Replace([new Thing { Id = 7, Name = "loaded" }]);

        Assert.Empty(dispatcher.Events);
    }

    static ChangeListener<Thing> Build(FakeRepository inner, RecordingDispatcher dispatcher, Thing? cached = null)
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        var listener = new ChangeListener<Thing>(inner.Read, retry, events: dispatcher);
        dispatcher.Listener = listener;
        if (cached is not null)
        {
            listener.Replace([cached]);
        }
        return listener;
    }

    static ChangeNotice Notice(int id, string writerId)
    {
        return new ChangeNotice
        {
            Id = id,
            Kind = nameof(Thing),
            WriterId = writerId,
        };
    }

    /// <summary>Records each Changed event, and the cached name of its aggregate at the moment it is dispatched.</summary>
    sealed class RecordingDispatcher : IDomainEventDispatcher
    {
        public ChangeListener<Thing>? Listener { get; set; }
        public List<Changed<Thing>> Events { get; } = [];
        public List<string?> StatesSeen { get; } = [];

        public Task Dispatch(IDomainEvent @event, CancellationToken cancellationToken = default)
        {
            var changed = Assert.IsType<Changed<Thing>>(@event);
            Events.Add(changed);
            StatesSeen.Add(Listener?.Cache.Find(changed.Id)?.Name);
            return Task.CompletedTask;
        }

        public Task Dispatch(Aggregate aggregate, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
