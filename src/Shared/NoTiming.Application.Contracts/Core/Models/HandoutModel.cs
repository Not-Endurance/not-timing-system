using NC.Krud.Abstractions;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Application.Contracts.Core.Models;

public class HandoutModel : IEventScoped, ISoftDeletableDocument, IKrudModel<Handout>, IParticipationReference
{
    public static HandoutModel From(Handout handout)
    {
        var model = new HandoutModel();
        model.MapFrom(handout);
        return model;
    }

    public int DomainVersion { get; set; }

    public int Id { get; set; }
    public string TenantId { get; set; } = StorageConstants.DEFAULT_TENANT;
    public int EventId { get; set; }
    // Stored in place of the participation. Not part of the API's JSON: clients send and receive the whole participation.
    [Newtonsoft.Json.JsonIgnore]
    public int ParticipationId { get; set; }
    public ParticipationModel Participation { get; set; } = default!;
    public bool IsDeleted { get; set; }
    public int? DeletedVersion { get; set; }

    public void MapFrom(Handout handout)
    {
        DomainVersion = handout.DomainVersion;
        Id = handout.Id;
        EventId = handout.EventId;
        var participation = handout.Entries.Single().Participation;
        ParticipationId = participation.Id;
        Participation = ParticipationModel.MapFrom(participation);
    }

    public Handout MapToEntity()
    {
        return new Handout(Participation.MapToEntity(), Id, storedDomainVersion: DomainVersion);
    }
}
