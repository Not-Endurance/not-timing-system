using System.Linq.Expressions;
using Microsoft.AspNetCore.OData.Query;
using MongoDB.Driver;
using NC.Domain.Exceptions;
using NC.Storage.Mongo;
using NC.Structures;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Api.Application.Mongo.Repositories;

/// <summary>
/// Stores documents that point to participations. A write keeps only the participation ids. A read fills in the current
/// participations, so every reader sees the same state as the participations collection.
/// </summary>
public abstract class ParticipationReferencingMongoRepository<T> : EventScopedMongoRepository<T>
    where T : class, IEventScoped, IIdentifiable
{
    readonly IMongoContext _context;
    readonly string _db;

    protected ParticipationReferencingMongoRepository(IMongoContext context, string db, string collection)
        : base(context, db, collection)
    {
        _context = context;
        _db = db;
    }

    protected abstract IEnumerable<IParticipationReference> GetReferences(T document);

    public override async Task Create(T item)
    {
        await Point(item);
        await base.Create(item);
    }

    public override async Task Update(T items)
    {
        await Point(items);
        await base.Update(items);
    }

    public override async Task<T?> Read(Expression<Func<T, bool>> filter)
    {
        return await Fill(await base.Read(filter));
    }

    public override async Task<T?> Read(int id)
    {
        return await Fill(await base.Read(id));
    }

    public override async Task<IEnumerable<T>> ReadMany()
    {
        return await Fill(await base.ReadMany());
    }

    public override async Task<IEnumerable<T>> ReadMany(Expression<Func<T, bool>> filter)
    {
        return await Fill(await base.ReadMany(filter));
    }

    public override async Task<IEnumerable<T>> ReadMany(ODataQueryOptions<T> options)
    {
        return await Fill(await base.ReadMany(options));
    }

    // A pointer to nothing would make the document unreadable, so it is refused when it is written.
    async Task Point(T document)
    {
        var references = GetReferences(document).ToList();
        foreach (var reference in references.Where(x => x.Participation != null))
        {
            reference.ParticipationId = reference.Participation.Id;
        }

        var ids = references.Select(x => x.ParticipationId).Distinct().ToList();
        var known = await Participations()
            .Find(x => x.EventId == document.EventId && ids.Contains(x.Id))
            .Project(x => x.Id)
            .ToListAsync();
        var missing = ids.Except(known).ToList();
        if (missing.Count != 0)
        {
            throw new DomainException(
                $"Participation '{string.Join(", ", missing)}' was not found in event '{document.EventId}'."
            );
        }
    }

    async Task<T?> Fill(T? document)
    {
        if (document == null)
        {
            return null;
        }
        return (await Fill([document])).Single();
    }

    async Task<IEnumerable<T>> Fill(IEnumerable<T> documents)
    {
        var filled = documents.ToList();
        var references = filled.SelectMany(GetReferences).ToList();
        if (references.Count == 0)
        {
            return filled;
        }

        var ids = references.Select(x => x.ParticipationId).Distinct().ToList();
        var participations = (await Participations().Find(x => ids.Contains(x.Id)).ToListAsync()).ToDictionary(x =>
            x.Id
        );
        foreach (var reference in references)
        {
            reference.Participation = participations.TryGetValue(reference.ParticipationId, out var participation)
                ? participation
                : throw new DomainException(
                    $"Participation '{reference.ParticipationId}' is used by a stored {typeof(T).Name} but does not exist."
                );
        }
        return filled;
    }

    IMongoCollection<ParticipationModel> Participations()
    {
        return _context
            .Client.GetDatabase(_db)
            .GetCollection<ParticipationModel>(MongoConstants.PARTICIPATIONS_COLLECTION);
    }
}
