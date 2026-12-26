namespace NC.Application.RealtimeChange;

/// <summary>Records how many remote changes had been applied when a write began. Created by <see cref="ChangeListener{T}.BeginWrite"/>.</summary>
internal readonly struct WriteTicket
{
    internal WriteTicket(long remoteChanges)
    {
        RemoteChanges = remoteChanges;
    }

    internal long RemoteChanges { get; }
}
