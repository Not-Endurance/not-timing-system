using NC.Application.RPC.Changes;
using NC.Structures;

namespace NC.Application.RealtimeChange;

/// <summary>The notice procedure for one aggregate type, as the realtime client sees it.</summary>
internal interface IChangeRegistration
{
    /// <summary>The name of the notice procedure the server calls for this aggregate type.</summary>
    string Procedure { get; }

    Task Apply(ChangeNotice notice, bool isRemote);
}

/// <summary>
/// Hands a notice to the listener for one aggregate type. The listener reads the aggregate and emits its change, so this
/// only routes the notice. A notice for another kind is ignored.
/// </summary>
internal sealed class ChangeRegistration<T> : IChangeRegistration
    where T : class, IIdentifiable
{
    readonly ChangeListener<T> _listener;

    public ChangeRegistration(ChangeListener<T> listener, string procedure)
    {
        _listener = listener;
        Procedure = procedure;
    }

    public string Procedure { get; }

    public Task Apply(ChangeNotice notice, bool isRemote)
    {
        return _listener.Handle(notice, isRemote);
    }
}
