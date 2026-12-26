using NC.Application.RealtimeChange;
using NC.Application.Retries;
using NC.Application.RPC.Changes;
using Xunit;

namespace NC.Tests.RealtimeChange;

public sealed class ChangeRegistrationTests
{
    [Fact]
    public async Task Apply_ShouldFetchTheChangeAndStoreIt()
    {
        var inner = new FakeRepository
        {
            OnRead = _ => Task.FromResult<Thing?>(new Thing { Id = 7, Name = "fetched" }),
        };
        var (registration, listener) = Build(inner);

        await registration.Apply(Notice(7, nameof(Thing), "another-client"), isRemote: true);

        Assert.Equal(new[] { 7 }, inner.Reads);
        Assert.Equal("fetched", listener.Cache.Single().Name);
    }

    [Fact]
    public async Task Apply_ForAnotherKind_ShouldIgnoreTheNotice()
    {
        var inner = new FakeRepository();
        var (registration, _) = Build(inner);

        await registration.Apply(Notice(7, "Other", "another-client"), isRemote: true);

        Assert.Empty(inner.Reads);
    }

    [Fact]
    public async Task Apply_WhenTheAggregateIsGone_ShouldLeaveTheCacheEmpty()
    {
        var inner = new FakeRepository { OnRead = _ => Task.FromResult<Thing?>(null) };
        var (registration, listener) = Build(inner);

        await registration.Apply(Notice(7, nameof(Thing), "another-client"), isRemote: true);

        Assert.Empty(listener.Cache);
    }

    [Fact]
    public async Task Apply_OwnNoticeForACachedAggregate_ShouldNotFetchIt()
    {
        // The write that sent this notice already stored the state it returned, so the notice needs no read.
        var inner = new FakeRepository();
        var (registration, listener) = Build(inner, cached: new Thing { Id = 7, Name = "cached" });

        await registration.Apply(Notice(7, nameof(Thing), "this-client"), isRemote: false);

        Assert.Empty(inner.Reads);
        Assert.Equal("cached", listener.Cache.Single().Name);
    }

    static (ChangeRegistration<Thing> Registration, ChangeListener<Thing> Listener) Build(
        FakeRepository inner,
        Thing? cached = null
    )
    {
        var retry = new TransientRetry(
            [TimeSpan.Zero],
            TransientReadFailures.IsTransient,
            (_, _) => Task.CompletedTask
        );
        var listener = new ChangeListener<Thing>(inner.Read, retry);
        if (cached is not null)
        {
            listener.Replace([cached]);
        }
        return (new ChangeRegistration<Thing>(listener, "ThingChanged"), listener);
    }

    static ChangeNotice Notice(int id, string kind, string writerId)
    {
        return new ChangeNotice
        {
            Id = id,
            Kind = kind,
            WriterId = writerId,
        };
    }
}
