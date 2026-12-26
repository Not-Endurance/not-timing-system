using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Tests.Outbox;

public sealed class ParticipationModelOutboxTests
{
    [Fact]
    public void PendingNotices_OfANewModel_ShouldBeEmptyNotNull()
    {
        var model = new ParticipationModel();

        Assert.Empty(model.PendingNotices);
    }

    [Fact]
    public void ToEvent_ShouldCarryTheParticipationIdAndTheWriterOfThatPendingNotice()
    {
        var model = new ParticipationModel { Id = 42 };
        var pending = new PendingNotice { WriterId = "client-a" };

        var notice = model.ToEvent(pending);

        Assert.Equal(42, notice.Id);
        Assert.Equal(42, notice.ParticipationId);
        Assert.Equal("client-a", notice.WriterId);
    }

    [Fact]
    public void ToEvent_ShouldNameTheClientAggregateAsKind()
    {
        var model = new ParticipationModel { Id = 42 };

        var notice = model.ToEvent(new PendingNotice { WriterId = "client-a" });

        Assert.Equal(typeof(Participation).Name, notice.Kind);
    }

    [Fact]
    public void ToEvent_ForTwoPendingWrites_ShouldKeepEachWriterSoNeitherIsLost()
    {
        var model = new ParticipationModel
        {
            Id = 42,
            PendingNotices = [new PendingNotice { WriterId = "client-a" }, new PendingNotice { WriterId = "client-b" }],
        };

        var writers = model.PendingNotices.Select(model.ToEvent).Select(notice => notice.WriterId).ToArray();

        Assert.Equal(new[] { "client-a", "client-b" }, writers);
    }
}
