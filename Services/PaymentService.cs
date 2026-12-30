using CampusConnect.Data;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using CampusConnect.Services.Events;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Services;

public sealed class PaymentService(
    ApplicationDbContext db,
    IEnumerable<IPaymentMethodStrategy> paymentStrategies,
    IApplicationEventPublisher eventPublisher) : IPaymentProcessor
{
    public async Task RecordAsync(
        Payment payment,
        string administratorId,
        CancellationToken cancellationToken = default)
    {
        var strategy = paymentStrategies.SingleOrDefault(item => item.Method == payment.Method)
            ?? throw new InvalidOperationException("Mode de paiement non pris en charge.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        payment.PaidAtUtc = DateTime.UtcNow;
        payment.RecordedById = administratorId;
        payment.Reference = string.IsNullOrWhiteSpace(payment.Reference)
            ? strategy.CreateReference()
            : payment.Reference.Trim();
        db.Payments.Add(payment);

        if (payment.SubscriptionId is int subscriptionId)
        {
            var subscription = await db.MemberSubscriptions
                .Include(item => item.Plan)
                .FirstOrDefaultAsync(item => item.Id == subscriptionId && item.MemberId == payment.MemberId, cancellationToken)
                ?? throw new InvalidOperationException("L'abonnement associé au paiement est introuvable.");

            if (payment.Amount != subscription.Plan.MonthlyPrice)
            {
                throw new InvalidOperationException(
                    $"Le montant doit correspondre au tarif du forfait ({subscription.Plan.MonthlyPrice:0.00} TND).");
            }

            subscription.ActivateFromPayment(DateTime.UtcNow, subscription.Plan.DurationDays);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await eventPublisher.PublishAsync(new PaymentRecordedEvent(payment.MemberId, payment.Amount), cancellationToken);
    }
}
