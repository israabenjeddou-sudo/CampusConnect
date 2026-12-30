using CampusConnect.Models.Entities;

namespace CampusConnect.Services;

public interface IAuditService
{
    Task RecordAsync(
        string actorUserId,
        string actorDisplayName,
        string action,
        string entityType,
        string entityId,
        string details,
        string requestId,
        CancellationToken cancellationToken = default);
}
