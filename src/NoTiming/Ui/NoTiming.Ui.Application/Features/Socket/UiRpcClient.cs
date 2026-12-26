using System.Collections.Concurrent;
using NC.Application.DomainEvents;
using NC.Application.Identity;
using NC.Application.RealtimeChange;
using NC.Application.RPC;
using NC.Application.RPC.Clients;
using NC.Injection;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Notices;
using NoTiming.Application.Contracts.Presentlists;
using NoTiming.Application.Contracts.Socket;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Core.Events;
using NoTiming.Domain.Core.Objects.Presentlists;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Ui.Application.Features.Core.Dashboard;

namespace NoTiming.Ui.Application.Features.Socket;

/// <summary>Receives participation change notices and presents the fetched state to the Ui's handlers.</summary>
public class UiRpcClient : RpcClient, IPresentlistActionPublisher, IScoped
{
    readonly ChangeListener<Participation> _changes;
    readonly IDomainEventDispatcher _domainEventDispatcher;
    readonly ISnapshotPublisher _snapshotPublisher;
    readonly TimeProvider _time;
    readonly ConcurrentDictionary<int, SemaphoreSlim> _turns = new();

    public UiRpcClient(
        IRpcSocket socket,
        IClientIdentity identity,
        ChangeListener<Participation> changes,
        IDomainEventDispatcher domainEventDispatcher,
        ISnapshotPublisher snapshotPublisher,
        TimeProvider time
    )
        : base(socket, identity)
    {
        _changes = changes;
        _domainEventDispatcher = domainEventDispatcher;
        _snapshotPublisher = snapshotPublisher;
        _time = time;
    }

    protected override void RegisterProcedures()
    {
        RegisterChangeProcedure<ParticipationChangedNotice>("ParticipationChanged", OnParticipationChanged);
    }

    public async Task PublishPresentation(PresentlistEntry entry)
    {
        var snapshot = new Snapshot(
            entry.Number,
            entry.AthleteName,
            entry.AthleteNameEnglish,
            new Timestamp(_time.GetLocalNow()),
            entry.EnglishNames
        );
        await _snapshotPublisher.PublishSnapshotsAsync(new SnapshotGroup([snapshot], SnapshotType.Present));
    }

    async Task OnParticipationChanged(ParticipationChangedNotice notice, bool isRemote)
    {
        // Notices for one participation are handled one at a time. Each read starts after its own notice has arrived,
        // and each dispatch reaches the handlers before the next notice's dispatch. Without this, a notice folded into
        // a read that was already running would dispatch a state read before its change, and dispatches could overtake.
        var turn = _turns.GetOrAdd(notice.Id, _ => new SemaphoreSlim(1, 1));
        await turn.WaitAsync();
        try
        {
            // The Ui applies no writes to the cache itself, so every notice is fetched, its own included. The dispatch
            // below still reports whether the change came from another client.
            await _changes.Handle(notice, isRemote: true);
            var participation = _changes.Cache.Find(notice.Id);
            if (participation == null)
            {
                return;
            }

            await _domainEventDispatcher.Dispatch(new ParticipationChanged(participation, isRemote));
        }
        finally
        {
            turn.Release();
        }
    }
}
