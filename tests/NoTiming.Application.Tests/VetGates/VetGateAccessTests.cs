using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using NC.Application.RPC;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.VetGates;
using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Core.Objects;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Tests.VetGates;

public sealed class VetGateAccessTests
{
    const int EVENT_ID = 1;
    const int USER_ID = 7;

    readonly OfficialRepository _officials = new();
    readonly VetGateAccess _access;

    public VetGateAccessTests()
    {
        _access = new VetGateAccess(
            new SocketContext(),
            new Authentication(),
            _officials,
            new EmptyRepository<Operator>()
        );
    }

    [Fact]
    public async Task CanRecordVetGate_WhenReadFailsOnReconnect_ShouldStayAsItWas()
    {
        await Connect();
        _officials.IsUnreachable = true;

        await Connect();

        Assert.True(_access.CanRecordVetGate);
    }

    [Fact]
    public async Task CanRecordVetGate_WhenRoleIsGoneOnReconnect_ShouldBeFalse()
    {
        await Connect();
        _officials.Role = OfficialRole.TechnicalDelegate;

        await Connect();

        Assert.False(_access.CanRecordVetGate);
    }

    [Fact]
    public async Task CanRecordVetGate_WhenReadFailsAfterDisconnecting_ShouldBeFalse()
    {
        await Connect();
        await _access.Handle(new EventDisconnected(EVENT_ID), CancellationToken.None);
        _officials.IsUnreachable = true;

        await Connect();

        Assert.False(_access.CanRecordVetGate);
    }

    Task Connect()
    {
        return _access.Handle(new EventConnected(EVENT_ID), CancellationToken.None);
    }

    sealed class SocketContext : INoTimingSocketContext
    {
        public bool IsConnected => true;
        public SocketConnectionStatus Status => SocketConnectionStatus.Connected;
        public EventInformation? Event { get; } =
            new(
                new Country(1, "Bulgaria", "BG", "BUL", "bg-BG"),
                "Event",
                "Sofia",
                new EventSpan(
                    new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
                    "Europe/Sofia"
                ),
                null,
                EVENT_ID
            );
    }

    sealed class Authentication : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, USER_ID.ToString())], "Test");
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
        }
    }

    sealed class OfficialRepository : EmptyRepository<Official>
    {
        public bool IsUnreachable { get; set; }
        public OfficialRole Role { get; set; } = OfficialRole.VeterinaryWriter;

        public override Task<IEnumerable<Official>> ReadMany()
        {
            return IsUnreachable
                ? throw new HttpRequestException("Unreachable")
                : Task.FromResult<IEnumerable<Official>>([new Official("Vera", null, Role, EVENT_ID, 1, USER_ID)]);
        }
    }

    class EmptyRepository<T> : IEventScopedRepository<T>
        where T : class
    {
        public virtual Task<IEnumerable<T>> ReadMany()
        {
            return Task.FromResult<IEnumerable<T>>([]);
        }

        public Task<IEnumerable<T>> ReadMany(Expression<Func<T, bool>> filter)
        {
            throw new NotSupportedException();
        }

        public Task Create(T item)
        {
            throw new NotSupportedException();
        }

        public Task<T?> Read(int id)
        {
            throw new NotSupportedException();
        }

        public Task<T?> Read(Expression<Func<T, bool>> filter)
        {
            throw new NotSupportedException();
        }

        public Task Update(T item)
        {
            throw new NotSupportedException();
        }

        public Task Delete(T item)
        {
            throw new NotSupportedException();
        }

        public Task DeleteMany(IEnumerable<T> items)
        {
            throw new NotSupportedException();
        }

        public Task DeleteMany(Expression<Func<T, bool>> filter)
        {
            throw new NotSupportedException();
        }
    }
}
