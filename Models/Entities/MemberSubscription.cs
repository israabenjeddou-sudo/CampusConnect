using CampusConnect.Models.Enums;

namespace CampusConnect.Models.Entities;

public sealed class MemberSubscription
{
    public int Id { get; set; }
    public string MemberId { get; set; } = string.Empty;
    public User Member { get; set; } = null!;
    public int PlanId { get; set; }
    public MembershipPlan Plan { get; set; } = null!;
    public DateTime StartsAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public MembershipStatus Status { get; set; } = MembershipStatus.Pending;
    public ICollection<Payment> Payments { get; set; } = [];

    public void ActivateFromPayment(DateTime nowUtc, int durationDays) =>
        MemberSubscriptionState.From(Status).ActivateFromPayment(this, nowUtc, durationDays);
}
