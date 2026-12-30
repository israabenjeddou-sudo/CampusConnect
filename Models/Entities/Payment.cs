using System.ComponentModel.DataAnnotations;
using CampusConnect.Models.Enums;

namespace CampusConnect.Models.Entities;

public sealed class Payment
{
    public int Id { get; set; }
    public string MemberId { get; set; } = string.Empty;
    public User Member { get; set; } = null!;
    public int? SubscriptionId { get; set; }
    public MemberSubscription? Subscription { get; set; }

    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;

    [Required, StringLength(100)]
    public string Reference { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Note { get; set; }

    public string? RecordedById { get; set; }
    public User? RecordedBy { get; set; }
}
