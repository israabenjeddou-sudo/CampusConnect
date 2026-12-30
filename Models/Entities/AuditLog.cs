using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Models.Entities;

public sealed class AuditLog
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string EntityType { get; set; } = string.Empty;

    [Required, StringLength(450)]
    public string EntityId { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Action { get; set; } = string.Empty;

    [Required, StringLength(450)]
    public string ActorUserId { get; set; } = string.Empty;

    [Required, StringLength(256)]
    public string ActorDisplayName { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Details { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string RequestId { get; set; } = string.Empty;

    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
