using NC.Application.Outbox;
using NC.Application.RPC.Changes;
using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Domain.Core.Aggregates;
using NoTiming.Domain.Enums;

namespace NoTiming.Application.Contracts.Core.Models;

public class ParticipationModel : IEventScoped, ISoftDeletableDocument, IKrudModel<Participation>, IOutbox
{
    public static ParticipationModel MapFrom(Participation participation)
    {
        var total = participation.GetTotal();

        return new ParticipationModel
        {
            DomainVersion = participation.DomainVersion,
            Id = participation.Id,
            EventId = participation.EventId,
            Category = participation.Category,
            Competition = CompetitionModel.MapFrom(participation.Competition),
            Combination = CombinationModel.MapFrom(participation.Combination),
            Phases = participation.Phases.Select(PhaseModel.MapFrom).ToArray(),
            Total = total == null ? null : TotalModel.Create(total),
            Eliminated = participation.Eliminated == null ? null : EliminatedModel.MapFrom(participation.Eliminated),
        };
    }

    // Explicit so the group is not a property the API or Mongo sees.
    string IOutbox.GroupId => EventId.ToString();

    public int DomainVersion { get; set; }

    public int Id { get; set; }
    public string TenantId { get; set; } = StorageConstants.DEFAULT_TENANT;
    public int EventId { get; set; }
    public ParticipationCategory Category { get; set; } = default!;
    public CompetitionModel Competition { get; set; } = default!;
    public CombinationModel Combination { get; set; } = default!;
    public PhaseModel[] Phases { get; set; } = default!;
    public TotalModel? Total { get; set; }
    public EliminatedModel? Eliminated { get; set; }
    public bool IsDeleted { get; set; }
    public int? DeletedVersion { get; set; }

    // Outbox. A write that changes the participation for clients adds a pending notice in the same update; the event bus takes them all off.
    // Not part of the API's JSON: clients never read these.
    [Newtonsoft.Json.JsonIgnore]
    public OutboxNotice[] PendingNotices { get; set; } = [];

    public ChangeNotice ToEvent(OutboxNotice pending)
    {
        return new ChangeNotice
        {
            Id = Id,
            Kind = nameof(Participation),
            WriterId = pending.WriterId,
        };
    }

    public Participation MapToEntity()
    {
        var competition = Competition.MapToEntity();
        var combination = Combination.MapToEntity();
        var phases = Phases!.Select(x => x.MapToEntity());
        var eliminated = Eliminated?.MapToEntity();
        return new Participation(
            Category,
            competition,
            combination,
            new(phases),
            eliminated,
            EventId,
            Id,
            storedDomainVersion: DomainVersion
        );
    }

    void IKrudModel<Participation>.MapFrom(Participation participation)
    {
        DomainVersion = participation.DomainVersion;
        var total = participation.GetTotal();

        Id = participation.Id;
        EventId = participation.EventId;
        Category = participation.Category;
        Competition = CompetitionModel.MapFrom(participation.Competition);
        Combination = CombinationModel.MapFrom(participation.Combination);
        Phases = participation.Phases.Select(PhaseModel.MapFrom).ToArray();
        Total = total == null ? null : TotalModel.Create(total);
        Eliminated = participation.Eliminated == null ? null : EliminatedModel.MapFrom(participation.Eliminated);
    }
}
