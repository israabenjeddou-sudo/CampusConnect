using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Models.Entities;

public sealed class MembershipPlan
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal MonthlyPrice { get; set; }

    [Range(1, 3650)]
    public int DurationDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public ICollection<MemberSubscription> Subscriptions { get; set; } = [];
}
