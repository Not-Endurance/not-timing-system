using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Net;
using MongoDB.Driver;
using NC.Application.CRUD.Ports;
using NC.Application.HTTP;
using NC.Application.RealtimeChange;
using NC.Domain.Abstractions;
using NC.Domain.Exceptions;
using NC.Exceptions;
using NC.Krud.Abstractions;
using NC.Structures;

namespace NC.Storage.REST;

/// <summary>
/// A repository over one REST endpoint. When a <see cref="ChangeListener{T}"/> is passed in, the repository applies its
/// own updates and deletes to that listener's cache, so the cache is current without a read. Without one, it only
/// sends requests. A failed request throws a <see cref="RepositoryException"/>, or a <see cref="DomainException"/> when
/// the store refused it with a message. A read of a missing row returns null.
/// </summary>
public abstract class ApiRepository<T, TModel> : IRepository<T>
    where T : class, IEntity
    where TModel : class, IKrudModel<T>, new()
{
    readonly string _endpoint;
    readonly IRepositoryScopeFactory<T>? _scopeFactory;
    readonly ChangeListener<T>? _changes;

    protected ApiRepository(
        string endpoint,
        NHttpClient client,
        IRepositoryScopeFactory<T>? scopeFactory = null,
        ChangeListener<T>? changes = null
    )
    {
        _endpoint = endpoint;
        Client = client;
        _scopeFactory = scopeFactory;
        _changes = changes;
    }

    protected NHttpClient Client { get; }
    protected string Endpoint => _endpoint;

    protected virtual string BuildEndpoint(object urn, Expression<Func<T, bool>>? filter = null)
    {
        GuardHelper.ThrowIfNullOrWhiteSpace(urn);
        return BuildEndpointCore($"{Endpoint}/{urn}", filter);
    }

    protected virtual string BuildEndpoint(object urn1, object urn2, Expression<Func<T, bool>>? filter = null)
    {
        GuardHelper.ThrowIfNullOrWhiteSpace(urn1);
        GuardHelper.ThrowIfNullOrWhiteSpace(urn2);
        return BuildEndpointCore($"{Endpoint}/{urn1}/{urn2}", filter);
    }

    protected virtual string BuildEndpoint(
        object urn1,
        object urn2,
        object urn3,
        Expression<Func<T, bool>>? filter = null
    )
    {
        GuardHelper.ThrowIfNullOrWhiteSpace(urn1);
        GuardHelper.ThrowIfNullOrWhiteSpace(urn2);
        GuardHelper.ThrowIfNullOrWhiteSpace(urn3);
        return BuildEndpointCore($"{Endpoint}/{urn1}/{urn2}/{urn3}", filter);
    }

    protected virtual string BuildEndpoint(Expression<Func<T, bool>>? filter = null)
    {
        return BuildEndpointCore(Endpoint, filter);
    }

    protected virtual Task<NHttpResponse> CreateCore(T item)
    {
        var model = MapModel(item);
        return Client.Post(BuildEndpoint(), model);
    }

    protected virtual Task<NHttpResponse> UpdateCore(T item)
    {
        var model = MapModel(item);
        return Client.Patch(BuildEndpoint(), model);
    }

    protected virtual TModel MapModel(T item)
    {
        var model = new TModel();
        model.MapFrom(item);
        return model;
    }

    [return: NotNullIfNotNull(nameof(model))]
    protected virtual T? MapEntity(TModel? model)
    {
        return model?.MapToEntity();
    }

    /// <summary>
    /// Sends a request and returns its data. A 404 returns null when <paramref name="missingIsNull"/> is set, because a
    /// missing row is an answer rather than a failure. Any other failed status throws the <see cref="RepositoryException"/>
    /// that the status calls for, and a refusal in the body throws a <see cref="DomainException"/> with the store's words.
    /// </summary>
    protected virtual async Task<TItem?> HandleRequest<TItem>(Task<NHttpResponse> request, bool missingIsNull = false)
        where TItem : class
    {
        var response = await Answer(request);
        if (missingIsNull && response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccess();
        var result = response.ReadResult<TItem>();
        if (!result.IsSuccess)
        {
            throw new DomainException(string.Join(Environment.NewLine, result.Errors));
        }

        return result.Data;
    }

    /// <summary>
    /// Runs a write that returns the aggregates it changed, and applies them through the listener when there is one. A
    /// command or a batch write of this repository goes through here, so the cache holds what the API returned.
    /// </summary>
    protected Task<TResult> TrackWrite<TResult>(Func<Task<TResult>> write, Func<TResult, IEnumerable<T>> changed)
    {
        return _changes is null ? write() : _changes.TrackWrite(write, changed);
    }

    public async Task Create(T item)
    {
        await HandleRequest<TModel>(CreateCore(item));
    }

    public async Task Delete(int id)
    {
        var url = BuildEndpoint(id);
        await TrackDelete([id], () => HandleRequest<Result.Empty>(Client.Delete(url)));
    }

    public async Task Delete(T item)
    {
        await Delete(item.Id);
    }

    public virtual async Task DeleteMany(Expression<Func<T, bool>> filter)
    {
        var items = await ReadMany(filter);
        await DeleteMany(items);
    }

    public virtual async Task DeleteMany(IEnumerable<T> items)
    {
        var deleted = items.ToList();
        var models = deleted.Select(MapModel).ToArray();
        if (models.Length == 0)
        {
            return;
        }

        await TrackDelete(
            deleted.Select(item => item.Id),
            () => HandleRequest<Result.Empty>(Client.Delete(BuildEndpoint(), models))
        );
    }

    public virtual async Task<T?> Read(Expression<Func<T, bool>> filter)
    {
        return (await ReadMany(filter)).FirstOrDefault();
    }

    public async Task<T?> Read(int id)
    {
        var url = BuildEndpoint(id);
        var model = await HandleRequest<TModel>(Client.Get(url), missingIsNull: true);
        return MapEntity(model);
    }

    public virtual async Task<IEnumerable<T>> ReadMany()
    {
        var models = await HandleRequest<IEnumerable<TModel>>(Client.Get(BuildEndpoint())) ?? [];
        return models.Select(x => MapEntity(x)!);
    }

    public virtual async Task<IEnumerable<T>> ReadMany(Expression<Func<T, bool>> filter)
    {
        if (ODataApiFilterAdapter.TryParseFilters(GetFilters(filter), out _))
        {
            var endpoint = BuildEndpoint(filter);
            var models = await HandleRequest<IEnumerable<TModel>>(Client.Get(endpoint)) ?? [];
            return models.Select(x => MapEntity(x)!);
        }

        // TODO: Warning logc with trace measurements for the fallback
        var predicate = filter.Compile();
        var results = await ReadMany();
        return results.Where(predicate);
    }

    public async Task Update(T item)
    {
        await TrackUpdate(item, () => HandleRequest<TModel>(UpdateCore(item)));
    }

    Task TrackUpdate(T item, Func<Task> write)
    {
        return _changes is null ? write() : _changes.TrackUpdate(item, write);
    }

    Task TrackDelete(IEnumerable<int> ids, Func<Task> write)
    {
        return _changes is null ? write() : _changes.TrackDelete(ids, write);
    }

    /// <summary>Awaits a request. Only a request that gets no answer at all is raised here, as a <see cref="StoreException"/>.</summary>
    static async Task<NHttpResponse> Answer(Task<NHttpResponse> request)
    {
        try
        {
            return await request;
        }
        catch (HttpRequestException ex)
        {
            throw new StoreException("The store could not be reached.", null, ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            throw new StoreException("The store did not answer in time.", null, ex);
        }
    }

    string BuildEndpointCore(string endpoint, Expression<Func<T, bool>>? filter = null)
    {
        var queryParams = ODataApiFilterAdapter.ParseFilters(GetFilters(filter));
        return HttpHelper.AddQueryString(endpoint, queryParams);
    }

    IEnumerable<Expression<Func<T, bool>>> GetFilters(Expression<Func<T, bool>>? filter = null)
    {
        var filters = new List<Expression<Func<T, bool>>>();
        if (_scopeFactory != null)
        {
            filters.Add(_scopeFactory.Create().Filter);
        }
        if (filter != null)
        {
            filters.Add(filter);
        }

        return filters;
    }
}
