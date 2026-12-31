using MediatR;
using Microsoft.AspNetCore.Components.Authorization;
using NC.Application.Authentication.User;
using NC.Application.Behinds.Adapters;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;

namespace NoTiming.Application.VetGates;

public class VetGateAccess
    : NStatefulService,
        IVetGateAccess,
        INotificationHandler<EventConnected>,
        INotificationHandler<EventDisconnected>
{
    readonly INoTimingSocketContext _socketContext;
    readonly AuthenticationStateProvider _authentication;
    readonly IEventScopedRepository<Official> _officials;
    readonly IEventScopedRepository<Operator> _operators;

    public VetGateAccess(
        INoTimingSocketContext socketContext,
        AuthenticationStateProvider authentication,
        IEventScopedRepository<Official> officials,
        IEventScopedRepository<Operator> operators
    )
    {
        _socketContext = socketContext;
        _authentication = authentication;
        _officials = officials;
        _operators = operators;
    }

    public bool CanRecordVetGate { get; private set; }

    protected override async Task<bool> InitializeState()
    {
        // Set once the answer is known, so that a failed read on a reconnect doesn't take the access away.
        CanRecordVetGate = await ReadAccess();
        return true;
    }

    public async Task Handle(EventConnected notification, CancellationToken cancellationToken)
    {
        await ReloadState();
    }

    public Task Handle(EventDisconnected notification, CancellationToken cancellationToken)
    {
        CanRecordVetGate = false;
        ClearState();
        return Task.CompletedTask;
    }

    async Task<bool> ReadAccess()
    {
        if (_socketContext.Event == null)
        {
            return false;
        }

        var user = (await _authentication.GetAuthenticationStateAsync()).User;
        if (!int.TryParse(NUserClaimsHelper.ResolveUserIdentifier(user), out var userId))
        {
            return false;
        }

        var operators = await _operators.ReadMany();
        var officials = await _officials.ReadMany();
        return VetGateAccessPolicy.CanRecord(
            user,
            operators.Any(x => x.UserId == userId),
            officials.Where(x => x.UserId == userId).Select(x => x.Role)
        );
    }
}
