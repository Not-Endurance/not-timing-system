using NC.Application.Identity;
using NC.Application.RPC;
using NC.Application.RPC.Changes;
using NC.Application.RPC.Clients;
using NC.Structures;

namespace NC.Application.RealtimeChange;

/// <summary>
/// The one notice connection RealtimeChange holds. Each registered aggregate type gets its notice procedure here.
/// Notices run one at a time, so a read cannot finish after the notice that follows it. Consumers do not use this
/// class: they register through <c>AddRealtimeChange</c> and react by handling <see cref="Changed{T}"/>. The server
/// names the same procedure through <see cref="GetProcedureNameFor{T}"/> when it sends a notice.
/// </summary>
public sealed class RealtimeChangeClient : RpcClient
{
    /// <summary>
    /// The name of the procedure that carries notices for <typeparamref name="T"/>. The server sends a notice to this name
    /// and every client registers it, so the two ends cannot drift apart.
    /// </summary>
    public static string GetProcedureNameFor<T>()
        where T : class, IIdentifiable
    {
        return GetProcedureNameFor(ChangeListener<T>.Kind);
    }

    /// <summary>The name of the procedure that carries notices for an aggregate of the given kind.</summary>
    public static string GetProcedureNameFor(string kind)
    {
        return $"{kind}Changed";
    }

    readonly IReadOnlyList<IChangeRegistration> _registrations;
    readonly SemaphoreSlim _gate = new(1, 1);

    internal RealtimeChangeClient(
        IRpcSocket socket,
        IClientIdentity identity,
        IEnumerable<IChangeRegistration> registrations
    )
        : base(socket, identity)
    {
        _registrations = registrations.ToList();
    }

    protected override void RegisterProcedures()
    {
        foreach (var registration in _registrations)
        {
            RegisterChangeProcedure<ChangeNotice>(
                registration.Procedure,
                (notice, isRemote) => Dispatch(registration, notice, isRemote)
            );
        }
    }

    async Task Dispatch(IChangeRegistration registration, ChangeNotice notice, bool isRemote)
    {
        await _gate.WaitAsync();
        try
        {
            await registration.Apply(notice, isRemote);
        }
        finally
        {
            _gate.Release();
        }
    }
}
