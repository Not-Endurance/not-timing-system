namespace NoTiming.Api.Application.Features.Ui.Authorization;

public interface IReceiveSnapshotAccessPolicy
{
    Task<bool> CanReceiveSnapshots(int userId, int eventId);
}
