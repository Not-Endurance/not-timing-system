namespace NoTiming.Application.Contracts.Access;

/// <summary>
/// The authorization policies of the API and the hubs. An endpoint without one still needs a signed-in user.
/// <list type="bullet">
/// <item><see cref="MANAGE_USER_ROLES"/>: the user has a role above Manager, so there is a role they may give.</item>
/// <item><see cref="MANAGER"/>: the user has the Manager role or a higher one.</item>
/// <item><see cref="STAFF"/>: the user is a manager, or an operator of at least one event.</item>
/// <item>
/// <see cref="OPERATE_EVENT"/>: the user is a manager, or an operator of the event that the request names. The event is the
/// <c>eventId</c> route value, or the group of a hub connection.
/// </item>
/// <item>
/// <see cref="RECORD_VET_GATE"/>: <see cref="VetGateAccessPolicy"/> lets the user record exams in the event that the
/// request names.
/// </item>
/// </list>
/// </summary>
public static class AccessPolicies
{
    public const string MANAGE_USER_ROLES = "NoTimingManageUserRoles";
    public const string MANAGER = "NoTimingManager";
    public const string STAFF = "NoTimingStaff";
    public const string OPERATE_EVENT = "NoTimingOperateEvent";
    public const string RECORD_VET_GATE = "NoTimingRecordVetGate";
}
