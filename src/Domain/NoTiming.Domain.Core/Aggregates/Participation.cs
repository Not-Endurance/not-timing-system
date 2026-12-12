using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;
using NoTiming.Domain.Core.Aggregates.Participations.Objects;
using NoTiming.Domain.Core.Objects.Payloads;
using static NoTiming.Domain.Core.Aggregates.SnapshotResultType;

namespace NoTiming.Domain.Core.Aggregates;

public class Participation : Aggregate, IEventScoped
{
    static readonly FailedToQualify OUT_OF_TIME = new([FailToQualifyCode.OT]);
    static readonly FailedToQualify SPEED_RESTRICTION = new([FailToQualifyCode.SP]);

    public Participation(
        ParticipationCategory category,
        Competition competition,
        Combination combination,
        PhaseCollection phases,
        Eliminated? notQualified,
        int eventId,
        int? id = null,
        int? storedDomainVersion = null
    )
        : base(id, storedDomainVersion: storedDomainVersion)
    {
        EventId = eventId;
        Category = category;
        Competition = competition;
        Combination = combination;
        Phases = phases;
        Eliminated = notQualified;
    }

    public int EventId { get; }
    public Competition Competition { get; }
    public Combination Combination { get; }
    public ParticipationCategory Category { get; }
    public PhaseCollection Phases { get; }
    public Eliminated? Eliminated { get; private set; }

    public bool IsEliminated()
    {
        return Eliminated != null;
    }

    public bool IsComplete()
    {
        return !IsEliminated() && Phases.All(x => x.IsComplete());
    }

    public Total? GetTotal()
    {
        if (Phases.All(x => !x.IsComplete()))
        {
            return null;
        }
        return new Total(Phases);
    }

    /// <summary>The last phase whose start time is before the given time. Phases that have not started are not included.</summary>
    public Phase? LastStartedPhase(DateTimeOffset now)
    {
        return Phases.LastOrDefault(x => x.StartTime != null && x.StartTime.ToDateTimeOffset() < now);
    }

    /// <summary>
    /// A handout is due when the last started phase is complete and is not the final phase. A phase's next phase starts
    /// after its rest, so the handout is due while the participation is resting.
    /// </summary>
    public bool IsHandoutDue(DateTimeOffset now)
    {
        var phase = LastStartedPhase(now);
        return phase != null && !phase.IsFinal && phase.IsComplete();
    }

    public override string ToString()
    {
        return Combine(Combination.GetDisplayName(Competition.EnglishNames), Phases, Eliminated);
    }

    //TODO rename to smthing better (including ISnapshotProcessor, IManualProcessor and other mentions..)
    public SnapshotResult Process(Snapshot snapshot)
    {
        var hasArriveTime = Phases.Current.ArriveTime != null;
        var result = Phases.Process(snapshot, EventId);
        if (result.Type == ActivePhaseComplete)
        {
            if (!Phases.SelectNext())
            {
                return SnapshotResult.NotApplied(EventId, snapshot, NotAppliedDueToParticipationComplete);
            }

            hasArriveTime = false;
            result = Phases.Process(snapshot, EventId);
        }
        if (Eliminated == null && result.Type == Applied)
        {
            EvaluatePhase(Phases.Current, hasArriveTime);
        }
        return result;
    }

    public void Update(IPhaseState state)
    {
        var phase = Phases.FirstOrDefault(x => x.Id == state.Id);
        GuardHelper.ThrowIfDefault(phase);

        var hasArriveTime = phase.ArriveTime != null;
        phase.Update(state);
        EvaluatePhase(phase, hasArriveTime);
    }

    public void ToggleRepresentation(bool isRequested)
    {
        if (isRequested)
        {
            var wasRequested = Phases.Current.IsReinspectionRequested;
            Phases.Current.RequireRepresentation();
            if (!wasRequested && Phases.Current.IsReinspectionRequested)
            {
                RequireRepresentation();
            }
        }
        else
        {
            Phases.Current.DisableRepresentation();
        }
    }

    public void ToggleInspection(bool isRequested)
    {
        if (isRequested)
        {
            var wasRequested = Phases.Current.IsRequiredInspectionRequested;
            Phases.Current.RequestInspection();
            if (!wasRequested && Phases.Current.IsRequiredInspectionRequested)
            {
                RequireInspection();
            }
        }
        else
        {
            // TODO: rename to IsInspectionRequested
            Phases.Current.IsRequiredInspectionRequested = false;
        }
    }

    public void Withdraw()
    {
        Eliminate(new Withdrawn());
    }

    public void Retire()
    {
        Eliminate(new Retired());
    }

    public void Disqualify(DisqualifyCode[] codes, string? reason)
    {
        Eliminate(new Disqualified(codes, reason));
    }

    public void FinishNotRanked(string reason)
    {
        Eliminate(new FinishedNotRanked(reason));
    }

    public void FailToQualify(FailToQualifyCode[] codes, string? reason)
    {
        Eliminate(new FailedToQualify(codes, reason));
    }

    public void Restore()
    {
        Eliminated = null;
        var qualificationRestored = new ParticipationRestored(this);
        Raise(qualificationRestored);

        if (!Phases.Current.IsComplete())
        {
            return;
        }

        Phases.StartIfNext();
        var phaseCompleted = new PhaseCompleted(this);
        Raise(phaseCompleted);
    }

    void EvaluatePhase(Phase phase, bool hadArriveTimeBeforeProcess)
    {
        if (
            ReferenceEquals(phase, Phases.Current)
            && !hadArriveTimeBeforeProcess
            && phase.ArriveTime != null
            && !phase.IsComplete()
        )
        {
            Arrive();
        }
        if (phase.ViolatesRecoveryTime())
        {
            Eliminate(OUT_OF_TIME);
            return;
        }
        if (Eliminated == OUT_OF_TIME || Eliminated == SPEED_RESTRICTION)
        {
            Restore();
        }
        if (!phase.IsComplete())
        {
            return;
        }
        if (!ReferenceEquals(phase, Phases.Current))
        {
            return;
        }

        Phases.StartIfNext();
        var phaseCompleted = new PhaseCompleted(this);
        Raise(phaseCompleted);
    }

    void Arrive()
    {
        Raise(new ParticipationArrived(this));
    }

    void Eliminate(Eliminated notQualified)
    {
        Eliminated = notQualified;
        var qualificationRevoked = new ParticipationEliminated(this);
        Raise(qualificationRevoked);
    }

    void RequireRepresentation()
    {
        Raise(new RepresentationRequired(this));
    }

    void RequireInspection()
    {
        Raise(new InspectionRequired(this));
    }
}
