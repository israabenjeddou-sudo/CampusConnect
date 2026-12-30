using CampusConnect.Models.Enums;

namespace CampusConnect.Services.Events;

public sealed class NotificationEventObserver(
    IUserNotificationService notifications,
    IRoleNotificationService roleNotifications) :
    IApplicationEventObserver<BookingCreatedEvent>,
    IApplicationEventObserver<BookingCancelledEvent>,
    IApplicationEventObserver<PaymentRecordedEvent>,
    IApplicationEventObserver<SubscriptionRequestedEvent>
{
    public Task HandleAsync(BookingCreatedEvent applicationEvent, CancellationToken cancellationToken = default) =>
        notifications.NotifyAsync(
            applicationEvent.CoachId,
            "Nouvelle réservation",
            $"Un membre a réservé « {applicationEvent.SessionTitle} ».",
            "/Coach/Sessions",
            cancellationToken);

    public Task HandleAsync(BookingCancelledEvent applicationEvent, CancellationToken cancellationToken = default) =>
        notifications.NotifyAsync(
            applicationEvent.CoachId,
            "Réservation annulée",
            $"Un membre a annulé sa place pour « {applicationEvent.SessionTitle} ».",
            "/Coach/Sessions",
            cancellationToken);

    public Task HandleAsync(PaymentRecordedEvent applicationEvent, CancellationToken cancellationToken = default) =>
        notifications.NotifyAsync(
            applicationEvent.MemberId,
            "Paiement enregistré",
            $"Votre paiement de {applicationEvent.Amount:0.00} TND a été enregistré.",
            "/Member/Payments",
            cancellationToken);

    public Task HandleAsync(SubscriptionRequestedEvent applicationEvent, CancellationToken cancellationToken = default) =>
        roleNotifications.NotifyRoleAsync(
            Roles.Administrator,
            "Demande d'abonnement",
            $"Un membre demande le forfait {applicationEvent.PlanName}. Enregistrez son paiement pour activer l'abonnement.",
            "/Admin/Payments",
            cancellationToken);
}
