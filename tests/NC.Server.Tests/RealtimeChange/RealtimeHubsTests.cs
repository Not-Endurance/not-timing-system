using NC.Application.Outbox;
using NC.Application.RPC.Changes;
using NC.Server.RealtimeChange;
using Xunit;

namespace NC.Server.Tests.RealtimeChange;

public sealed class RealtimeHubsTests
{
    [Fact]
    public async Task Deliver_ShouldSendEachPendingNoticeInOrderToEveryHubUnderTheProcedureForItsKind()
    {
        var sent = new List<(string Group, string Procedure, string Writer)>();
        var hubs = new RealtimeHubs();
        hubs.Add((group, procedure, notice) => Record(sent, group, procedure, notice));
        hubs.Add((group, procedure, notice) => Record(sent, group, procedure, notice));
        var document = new TestOutbox
        {
            GroupId = "42",
            PendingNotices = [new OutboxNotice { WriterId = "first" }, new OutboxNotice { WriterId = "second" }],
        };

        await hubs.Deliver(document);

        Assert.Equal(
            new[]
            {
                ("42", "ParticipationChanged", "first"),
                ("42", "ParticipationChanged", "first"),
                ("42", "ParticipationChanged", "second"),
                ("42", "ParticipationChanged", "second"),
            },
            sent
        );
    }

    [Fact]
    public async Task Deliver_WithNoPendingNotices_ShouldSendNothing()
    {
        var sent = new List<(string Group, string Procedure, string Writer)>();
        var hubs = new RealtimeHubs();
        hubs.Add((group, procedure, notice) => Record(sent, group, procedure, notice));

        await hubs.Deliver(new TestOutbox { GroupId = "42" });

        Assert.Empty(sent);
    }

    static Task Record(
        List<(string Group, string Procedure, string Writer)> sent,
        string group,
        string procedure,
        ChangeNotice notice
    )
    {
        sent.Add((group, procedure, notice.WriterId));
        return Task.CompletedTask;
    }

    sealed class TestOutbox : IOutbox
    {
        public string GroupId { get; init; } = string.Empty;

        public OutboxNotice[] PendingNotices { get; set; } = [];

        public ChangeNotice ToEvent(OutboxNotice pending)
        {
            return new ChangeNotice
            {
                Id = 1,
                Kind = "Participation",
                WriterId = pending.WriterId,
            };
        }
    }
}
