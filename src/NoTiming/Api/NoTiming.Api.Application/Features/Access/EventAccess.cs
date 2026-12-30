using System.Linq.Expressions;
using System.Security.Claims;
using NC.Application.CRUD.Ports;
using NC.Server.Authentication.Interface;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Setup.Models;
using CoreOperatorModel = NoTiming.Application.Contracts.Core.Models.OperatorModel;

namespace NoTiming.Api.Application.Features.Access;

internal sealed class EventAccess : IEventAccess
{
    readonly IRepository<CoreOperatorModel> _operators;
    readonly IRepository<ConfigureEventModel> _configureEvents;

    public EventAccess(IRepository<CoreOperatorModel> operators, IRepository<ConfigureEventModel> configureEvents)
    {
        _operators = operators;
        _configureEvents = configureEvents;
    }

    public async Task<bool> CanOperate(ClaimsPrincipal user, int eventId)
    {
        if (user.GetSignedInUserId() is not { } userId)
        {
            return false;
        }

        // An event keeps the id of its setup when it starts, so one event id finds both.
        return UserRoleHierarchy.HasAtLeast(user, UserRoles.MANAGER)
            || await IsOperator(
                x => x.EventId == eventId && x.UserId == userId,
                x => x.Id == eventId && x.Operators.Any(y => y.User.Id == userId)
            );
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

    async Task<bool> IsOperator(
        Expression<Func<CoreOperatorModel, bool>> started,
        Expression<Func<ConfigureEventModel, bool>> setup
    )
    {
        return await _operators.Read(started) != null || await _configureEvents.Read(setup) != null;
    }
}
