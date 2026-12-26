using System.Linq.Expressions;
using Microsoft.AspNetCore.OData.Query;
using MongoDB.Driver;
using NC.Domain.Exceptions;
using NC.Storage.Mongo;
using NC.Structures;
using NoTiming.Application.Contracts.Shared;
using NoTiming.Domain.Core.Aggregates;

namespace NoTiming.Api.Application.Mongo.Repositories;

/// <summary>
/// Stores documents that reference documents of another collection by id. The mapping writes only the ids. A read loads the
/// current referenced documents, so every reader sees the same state as their own collection.
/// </summary>
public abstract class ReferencingMongoRepository<T, TReference> : EventScopedMongoRepository<T>
    where T : class, IEventScoped, IIdentifiable
    where TReference : class, IEventScoped, IIdentifiable
{
    readonly IMongoContext _context;
    readonly string _db;
    readonly string _referenceCollection;

    protected ReferencingMongoRepository(
        IMongoContext context,
        string db,
        string collection,
        string referenceCollection
    )
        : base(context, db, collection)
    {
        _context = context;
        _db = db;
        _referenceCollection = referenceCollection;
    }

    protected abstract IEnumerable<IReferencing<TReference>> GetReferences(T document);

    public override async Task Create(T item)
    {
        await EnsureReferencesExist(item);
        await base.Create(item);
    }

    public override async Task Update(T items)
    {
        await EnsureReferencesExist(items);
        await base.Update(items);
    }

    public override async Task<T?> Read(Expression<Func<T, bool>> filter)
    {
        return await LoadReferences(await base.Read(filter));
    }

    public override async Task<T?> Read(int id)
    {
        return await LoadReferences(await base.Read(id));
    }

    public override async Task<IEnumerable<T>> ReadMany()
    {
        return await LoadReferences(await base.ReadMany());
    }

    public override async Task<IEnumerable<T>> ReadMany(Expression<Func<T, bool>> filter)
    {
        return await LoadReferences(await base.ReadMany(filter));
    }

    public override async Task<IEnumerable<T>> ReadMany(ODataQueryOptions<T> options)
    {
        return await LoadReferences(await base.ReadMany(options));
    }

    // A reference to nothing would make the document unreadable, so it is refused when it is written.
    async Task EnsureReferencesExist(T document)
    {
        var ids = GetIds([document]);
        var known = await References()
            .Find(x => x.EventId == document.EventId && ids.Contains(x.Id))
            .Project(x => x.Id)
            .ToListAsync();
        var missing = ids.Except(known).ToList();
        if (missing.Count != 0)
        {
            throw new DomainException(
                $"{typeof(TReference).Name} '{string.Join(", ", missing)}' was not found in event '{document.EventId}'."
            );
        }
    }

    async Task<T?> LoadReferences(T? document)
    {
        return document == null ? null : (await LoadReferences([document])).Single();
    }

    async Task<IEnumerable<T>> LoadReferences(IEnumerable<T> documents)
    {
        var loaded = documents.ToList();
        var ids = GetIds(loaded);
        if (ids.Count == 0)
        {
            return loaded;
        }

        var current = (await References().Find(x => ids.Contains(x.Id)).ToListAsync()).ToDictionary(x => x.Id);
        foreach (var referencing in loaded.SelectMany(GetReferences))
        {
            var id = referencing.Reference.Id;
            referencing.Reference = current.TryGetValue(id, out var reference)
                ? reference
                : throw new DomainException(
                    $"{typeof(TReference).Name} '{id}' is used by a stored {typeof(T).Name} but does not exist."
                );
        }
        return loaded;
    }

    List<int> GetIds(IEnumerable<T> documents)
    {
        return documents
            .SelectMany(GetReferences)
            .Select(x =>
                x.Reference?.Id
                ?? throw new DomainException($"{typeof(T).Name} must reference a {typeof(TReference).Name}.")
            )
            .Distinct()
            .ToList();
    }

    IMongoCollection<TReference> References()
    {
        return _context.Client.GetDatabase(_db).GetCollection<TReference>(_referenceCollection);
    }
}
