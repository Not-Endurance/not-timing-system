using System.Linq.Expressions;
using System.Security.Claims;
using NC.Application.CRUD.Ports;
using NC.Server.Authentication.Interface;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Setup.Models;
using CoreOfficialModel = NoTiming.Application.Contracts.Core.Models.OfficialModel;
using CoreOperatorModel = NoTiming.Application.Contracts.Core.Models.OperatorModel;

namespace NoTiming.Api.Application.Features.Access;

internal sealed class EventAccess : IEventAccess
{
    readonly IRepository<CoreOperatorModel> _operators;
    readonly IRepository<CoreOfficialModel> _officials;
    readonly IRepository<ConfigureEventModel> _configureEvents;

    public EventAccess(
        IRepository<CoreOperatorModel> operators,
        IRepository<CoreOfficialModel> officials,
        IRepository<ConfigureEventModel> configureEvents
    )
    {
        _operators = operators;
        _officials = officials;
        _configureEvents = configureEvents;
    }

    public async Task<bool> CanOperate(ClaimsPrincipal user, int eventId)
    {
        if (user.GetSignedInUserId() is not { } userId)
        {
            return false;
        }

        return UserRoleHierarchy.HasAtLeast(user, UserRoles.MANAGER) || await IsOperator(userId, eventId);
    }

    public async Task<bool> CanRecordVetGate(ClaimsPrincipal user, int eventId)
    {
        if (user.GetSignedInUserId() is not { } userId)
        {
            return false;
        }

        var officials = await _officials.ReadMany(x => x.EventId == eventId && x.UserId == userId);
        return VetGateAccessPolicy.CanRecord(user, await IsOperator(userId, eventId), officials.Select(x => x.Role));
    }

    public async Task<bool> IsStaff(ClaimsPrincipal user)
    {
        if (user.GetSignedInUserId() is not { } userId)
        {
            return false;
        }

        return UserRoleHierarchy.HasAtLeast(user, UserRoles.MANAGER)
            || await IsOperator(x => x.UserId == userId, x => x.Operators.Any(y => y.User.Id == userId));
    }

    Task<bool> IsOperator(int userId, int eventId)
    {
        // An event keeps the id of its setup when it starts, so one event id finds both.
        return IsOperator(
            x => x.EventId == eventId && x.UserId == userId,
            x => x.Id == eventId && x.Operators.Any(y => y.User.Id == userId)
        );
    }

    async Task<bool> IsOperator(
        Expression<Func<CoreOperatorModel, bool>> started,
        Expression<Func<ConfigureEventModel, bool>> setup
    )
    {
        return await _operators.Read(started) != null || await _configureEvents.Read(setup) != null;
    }
}
