using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Contracts.Core.Models;

public class HandoutModel : IEventScoped, ISoftDeletableDocument, IKrudModel<Handout>, IReferencing<ParticipationModel>
{
    public static HandoutModel From(Handout handout)
    {
        var model = new HandoutModel();
        model.MapFrom(handout);
        return model;
    }

    ParticipationModel IReferencing<ParticipationModel>.Reference
    {
        get => Participation;
        set => Participation = value;
    }

    public int DomainVersion { get; set; }

    public int Id { get; set; }
    public string TenantId { get; set; } = StorageConstants.DEFAULT_TENANT;
    public int EventId { get; set; }
    public ParticipationModel Participation { get; set; } = default!;
    public bool IsDeleted { get; set; }
    public int? DeletedVersion { get; set; }

    public void MapFrom(Handout handout)
    {
        DomainVersion = handout.DomainVersion;
        Id = handout.Id;
        EventId = handout.EventId;
        Participation = ParticipationModel.MapFrom(handout.Entries.Single().Participation);
    }

    public Handout MapToEntity()
    {
        return new Handout(Participation.MapToEntity(), Id, storedDomainVersion: DomainVersion);
    }
}
