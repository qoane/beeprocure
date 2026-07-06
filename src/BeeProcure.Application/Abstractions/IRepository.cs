using System.Linq.Expressions;
using BeeProcure.Domain.Common;

namespace BeeProcure.Application.Abstractions;

/// <summary>
/// Persistence abstraction. Implemented by EF Core (SQL Server) in production
/// and by an in-memory store for demos/tests, so the engines never care which.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetAsync(Guid id, CancellationToken ct = default);
    Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
