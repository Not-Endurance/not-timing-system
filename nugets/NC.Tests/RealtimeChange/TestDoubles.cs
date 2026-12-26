using System.Linq.Expressions;
using NC.Application.CRUD.Ports;
using NC.Domain.Abstractions;
using NC.Structures;

namespace NC.Tests.RealtimeChange;

internal sealed class Thing : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>A repository that records its calls. The test controls the server state through <see cref="OnRead"/> and <see cref="Stored"/>.</summary>
internal sealed class FakeRepository : IRepository<Thing>
{
    public Func<int, Task<Thing?>> OnRead { get; set; } = _ => Task.FromResult<Thing?>(null);
    public Func<Task> OnWrite { get; set; } = () => Task.CompletedTask;
    public List<int> Reads { get; } = [];
    public List<string> Writes { get; } = [];
    public List<Thing> Stored { get; } = [];

    public Task<Thing?> Read(int id)
    {
        Reads.Add(id);
        return OnRead(id);
    }

    public Task<Thing?> Read(Expression<Func<Thing, bool>> filter)
    {
        throw new NotSupportedException();
    }

    public Task<IEnumerable<Thing>> ReadMany()
    {
        return Task.FromResult<IEnumerable<Thing>>(Stored.ToList());
    }

    public Task<IEnumerable<Thing>> ReadMany(Expression<Func<Thing, bool>> filter)
    {
        return Task.FromResult<IEnumerable<Thing>>(Stored.Where(filter.Compile()).ToList());
    }

    public async Task Create(Thing item)
    {
        Writes.Add("Create");
        await OnWrite();
    }

    public async Task Update(Thing item)
    {
        Writes.Add("Update");
        await OnWrite();
    }

    public async Task Delete(Thing item)
    {
        Writes.Add("Delete");
        await OnWrite();
    }

    public async Task DeleteMany(IEnumerable<Thing> items)
    {
        Writes.Add("DeleteMany");
        await OnWrite();
    }

    public async Task DeleteMany(Expression<Func<Thing, bool>> filter)
    {
        Writes.Add("DeleteMany(filter)");
        await OnWrite();
    }
}
