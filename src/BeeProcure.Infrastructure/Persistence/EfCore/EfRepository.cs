#if EFCORE
using System.Linq.Expressions;
using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BeeProcure.Infrastructure.Persistence.EfCore;

public class EfRepository<T>(AppDbContext db) : IRepository<T> where T : BaseEntity
{
    public Task<T?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<List<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
    {
        IQueryable<T> q = db.Set<T>();
        if (predicate is not null) q = q.Where(predicate);
        return q.OrderBy(e => e.CreatedAt).ToListAsync(ct);
    }

    public async Task AddAsync(T entity, CancellationToken ct = default) => await db.Set<T>().AddAsync(entity, ct);
    public Task UpdateAsync(T entity, CancellationToken ct = default)
    { db.Set<T>().Update(entity); return Task.CompletedTask; }
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

public static class EfCoreRegistration
{
    public static IServiceCollection AddEfCorePersistence(
        this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString));
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        return services;
    }
}
#endif
