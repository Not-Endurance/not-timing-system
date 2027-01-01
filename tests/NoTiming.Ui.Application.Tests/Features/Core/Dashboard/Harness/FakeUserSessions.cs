using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Application.UserSession;

namespace NoTiming.Ui.Application.Tests.Features.Core.Dashboard.Harness;

/// <summary>A server that keeps one person's session in memory, and that a test can make fail or wait.</summary>
internal sealed class FakeUserSessions : INoTimingUserSessionRepository
{
    public NoTimingUserSessionStateModel State { get; } = new();
    public List<string> SentChangeIds { get; } = [];

    /// <summary>Runs before a change is applied. What it throws is the answer.</summary>
    public Action<int> OnSave { get; set; } = _ => { };
    /// <summary>Runs after a group was added, so what it throws is a lost answer.</summary>
    public Action OnSent { get; set; } = () => { };
    public Func<Task> OnRead { get; set; } = () => Task.CompletedTask;

    public Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier)
    {
        throw new NotSupportedException();
    }

    public async Task<NoTimingUserSessionModel?> ReadByUserIdentifier(string userIdentifier, int eventId)
    {
        var session = new NoTimingUserSessionModel { UserIdentifier = userIdentifier, EventId = eventId };
        session.ReplaceState(State);
        await OnRead();
        return session;
    }

    public Task<SnapshotSaveResultModel> SaveSnapshot(
        int eventId,
        SnapshotSaveModel change,
        CancellationToken cancellationToken = default
    )
    {
        OnSave(change.Snapshot.Number);
        var result = change.Resolve(State.SnapshotSelections.FirstOrDefault(x => x.Number == change.Snapshot.Number));
        State.Save(change);
        return Task.FromResult(result);
    }

    public Task<SnapshotModel?> RemoveSnapshot(
        int eventId,
        SnapshotRemovalModel change,
        CancellationToken cancellationToken = default
    )
    {
        State.Remove(change);
        return Task.FromResult(State.SnapshotSelections.FirstOrDefault(x => x.Number == change.Number));
    }

    public Task AppendSent(int eventId, SentSnapshotsModel change, CancellationToken cancellationToken = default)
    {
        SentChangeIds.Add(change.Group.ChangeId!);
        State.AddSent(change);
        OnSent();
        return Task.CompletedTask;
    }

    public Task Watch(string userIdentifier, int eventId, int participationId)
    {
        throw new NotSupportedException();
    }

    public Task Unwatch(string userIdentifier, int eventId, int participationId)
    {
        throw new NotSupportedException();
    }

    public Task Delete(NoTimingUserSessionModel item)
    {
        throw new NotSupportedException();
    }
}
