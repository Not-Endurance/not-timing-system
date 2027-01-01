using NC.Domain.Exceptions;
using NC.Injection;
using NoTiming.Application.Contracts.Core;
using NoTiming.Application.Contracts.Presentlists;
using NoTiming.Application.Contracts.Watcher.Models;
using NoTiming.Domain.Core.Objects.Presentlists;
using NoTiming.Domain.Enums;
using NoTiming.Domain.Objects;
using NoTiming.Domain.Watcher;
using NoTiming.Ui.Application.Features.Core.Dashboard;

namespace NoTiming.Ui.Application.Features.Socket;

/// <summary>Publishes a presented athlete as a snapshot, so the presentation reaches the dashboards.</summary>
public class UiPresentlistActionPublisher : IPresentlistActionPublisher, IScoped
{
    readonly IParticipationRepository _participations;
    readonly TimeProvider _time;

    public UiPresentlistActionPublisher(IParticipationRepository participations, TimeProvider time)
    {
        _participations = participations;
        _time = time;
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
        var outcome = await _participations.ApplySnapshots(new SnapshotGroup([snapshot], SnapshotType.Present));
        var refusal = outcome.Entries.FirstOrDefault(x => x.IsRefused);
        if (refusal != null)
        {
            throw new DomainException($"#{refusal.Number}: {refusal.Reason}");
        }
    }
}
