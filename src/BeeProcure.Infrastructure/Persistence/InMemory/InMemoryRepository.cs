using System.Collections.Concurrent;
using System.Linq.Expressions;
using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Common;

namespace BeeProcure.Infrastructure.Persistence.InMemory;

public class InMemoryStore
{
    public ConcurrentDictionary<(Type, Guid), BaseEntity> Data { get; } = new();
}

public class InMemoryRepository<T>(InMemoryStore store) : IRepository<T> where T : BaseEntity
{
    public Task<T?> GetAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(store.Data.TryGetValue((typeof(T), id), out var e) ? (T?)e : null);

    public Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
    {
        var query = store.Data.Where(kv => kv.Key.Item1 == typeof(T)).Select(kv => (T)kv.Value);
        if (predicate is not null) query = query.Where(predicate.Compile());
        return Task.FromResult(query.OrderBy(e => e.CreatedAt).ToList());
    }

    public Task AddAsync(T entity, CancellationToken ct = default)
    { store.Data[(typeof(T), entity.Id)] = entity; return Task.CompletedTask; }

    public Task UpdateAsync(T entity, CancellationToken ct = default)
    { store.Data[(typeof(T), entity.Id)] = entity; return Task.CompletedTask; }

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}
