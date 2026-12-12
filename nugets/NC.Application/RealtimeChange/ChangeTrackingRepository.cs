using System.Linq.Expressions;
using NC.Application.CRUD.Ports;
using NC.Structures;

namespace NC.Application.RealtimeChange;

/// <summary>
/// The repository consumers write through. Updates and deletes go to the inner repository and are then applied to the
/// listener's cache. Reads pass straight through and never touch the cache.
/// </summary>
/// <remarks>
/// The ports report a rejected write only through logging, so a rejected update or delete is applied anyway. It stays
/// in the cache until that aggregate changes again. A created aggregate is not applied here, because the port does not
/// return its Id. It reaches the cache only through a change notice for it, and the server does not send one for every
/// create. See docs/adr/0002-write-through-change-cache.md.
/// </remarks>
public sealed class ChangeTrackingRepository<T> : IRepository<T>
    where T : class, IIdentifiable
{
    readonly IRepository<T> _inner;
    readonly ChangeListener<T> _listener;

    public ChangeTrackingRepository(IRepository<T> inner, ChangeListener<T> listener)
    {
        _inner = inner;
        _listener = listener;
    }

    public Task<T?> Read(int id)
    {
        return _inner.Read(id);
    }

    public Task<T?> Read(Expression<Func<T, bool>> filter)
    {
        return _inner.Read(filter);
    }

    public Task<IEnumerable<T>> ReadMany()
    {
        return _inner.ReadMany();
    }

    public Task<IEnumerable<T>> ReadMany(Expression<Func<T, bool>> filter)
    {
        return _inner.ReadMany(filter);
    }

    public Task Create(T item)
    {
        return _inner.Create(item);
    }

    public async Task Update(T item)
    {
        var ticket = _listener.BeginWrite();
        await _inner.Update(item);
        await _listener.ApplyWritten(ticket, item);
    }

    public async Task Delete(T item)
    {
        var ticket = _listener.BeginWrite();
        await _inner.Delete(item);
        await _listener.ApplyDeleted(ticket, item.Id);
    }

    public async Task DeleteMany(IEnumerable<T> items)
    {
        var deleted = items.ToList();
        var ticket = _listener.BeginWrite();
        await _inner.DeleteMany(deleted);
        await Task.WhenAll(deleted.Select(item => _listener.ApplyDeleted(ticket, item.Id)));
    }

    public async Task DeleteMany(Expression<Func<T, bool>> filter)
    {
        var items = await ReadMany(filter);
        await DeleteMany(items);
    }
}
