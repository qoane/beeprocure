using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Auditing;

namespace BeeProcure.Infrastructure.Identity;

public class AuditService(IRepository<AuditLog> repo, ICurrentUser user) : IAuditService
{
    public async Task LogAsync(string action, string entityType, Guid? entityId, string details = "", CancellationToken ct = default)
    {
        await repo.AddAsync(new AuditLog
        {
            Actor = user.UserName, ActorRole = user.Role,
            Action = action, EntityType = entityType, EntityId = entityId, Details = details
        }, ct);
        await repo.SaveChangesAsync(ct);
    }
}
