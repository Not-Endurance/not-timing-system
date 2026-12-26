using NoTiming.Domain.Core.Aggregates.Results;

namespace NoTiming.Domain.Core.Aggregates;

public sealed class Handout : Result
{
    public Handout(Participation participation, int? id = null, int? storedDomainVersion = null)
        : base(
            id,
            null,
            participation.Competition.Name,
            participation.Competition.EnglishNames,
            participation.Category,
            [new ParticipationResult(participation)],
            participation.EventId,
            storedDomainVersion
        ) { }

    // Version 2: stored with the participation's id in place of a copy of the participation.
    public override int DomainVersion => 2;
}
