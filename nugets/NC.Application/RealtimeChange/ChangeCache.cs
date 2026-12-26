using NC.Events;
using NC.Observables;
using NC.Observables.Structures;
using NC.Structures;

namespace NC.Application.RealtimeChange;

/// <summary>
/// The latest known state of one aggregate type, read-only for consumers. Only a <see cref="ChangeListener{T}"/> writes to it.
/// </summary>
public sealed class ChangeCache<T> : IReadOnlyList<T>, IObservable
    where T : IIdentifiable
{
    readonly ObservableList<T> _items = new();

    public T this[int index] => _items[index];

    public int Count => _items.Count;

    public IEventSubscriber ObservableEvent => _items.ObservableEvent;

    internal bool Contains(int id)
    {
        return _items.Any(item => item.Id == id);
    }

    internal void Put(T item)
    {
        _items.AddOrReplace(item);
    }

    internal void Remove(int id)
    {
        _items.Remove(id);
    }

    /// <summary>The cached state with this Id, or null when none is cached.</summary>
    public T? Find(int id)
    {
        return _items.FirstOrDefault(item => item.Id == id);
    }

    public IEnumerator<T> GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
