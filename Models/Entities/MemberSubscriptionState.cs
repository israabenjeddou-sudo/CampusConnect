using CampusConnect.Models.Enums;

namespace CampusConnect.Models.Entities;

internal abstract class MemberSubscriptionState
{
    public static MemberSubscriptionState From(MembershipStatus status) =>
        status switch
        {
            MembershipStatus.Pending => new PendingSubscriptionState(),
            MembershipStatus.Active => new ActiveSubscriptionState(),
            MembershipStatus.Expired => new ExpiredSubscriptionState(),
            MembershipStatus.Cancelled => new CancelledSubscriptionState(),
            _ => throw new InvalidOperationException($"Statut d'abonnement inconnu : {status}.")
        };

    public abstract void ActivateFromPayment(MemberSubscription subscription, DateTime nowUtc, int durationDays);

    protected static void Extend(MemberSubscription subscription, DateTime nowUtc, int durationDays, bool resetStart)
    {
        if (resetStart)
        {
            subscription.StartsAtUtc = nowUtc;
        }

        var start = subscription.ExpiresAtUtc > nowUtc ? subscription.ExpiresAtUtc : nowUtc;
        subscription.ExpiresAtUtc = start.AddDays(durationDays);
        subscription.Status = MembershipStatus.Active;
    }
}

internal sealed class PendingSubscriptionState : MemberSubscriptionState
{
    public override void ActivateFromPayment(MemberSubscription subscription, DateTime nowUtc, int durationDays) =>
        Extend(subscription, nowUtc, durationDays, resetStart: true);
}

internal sealed class ActiveSubscriptionState : MemberSubscriptionState
{
    public override void ActivateFromPayment(MemberSubscription subscription, DateTime nowUtc, int durationDays) =>
        Extend(subscription, nowUtc, durationDays, resetStart: false);
}

internal sealed class ExpiredSubscriptionState : MemberSubscriptionState
{
    public override void ActivateFromPayment(MemberSubscription subscription, DateTime nowUtc, int durationDays) =>
        Extend(subscription, nowUtc, durationDays, resetStart: true);
}

internal sealed class CancelledSubscriptionState : MemberSubscriptionState
{
    public override void ActivateFromPayment(MemberSubscription subscription, DateTime nowUtc, int durationDays) =>
        Extend(subscription, nowUtc, durationDays, resetStart: true);
}
