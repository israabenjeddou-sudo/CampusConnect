using CampusConnect.Data;
using CampusConnect.Models.Entities;

namespace CampusConnect.Services;

public sealed class AuditService(ApplicationDbContext db) : IAuditService
{
    public async Task RecordAsync(
        string actorUserId,
        string actorDisplayName,
        string action,
        string entityType,
        string entityId,
        string details,
        string requestId,
        CancellationToken cancellationToken = default)
    {
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            ActorDisplayName = actorDisplayName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            RequestId = requestId,
            OccurredAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
