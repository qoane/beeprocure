namespace BeeProcure.Application.Abstractions;

public interface IAuditService
{
    Task LogAsync(string action, string entityType, Guid? entityId, string details = "", CancellationToken ct = default);
}
