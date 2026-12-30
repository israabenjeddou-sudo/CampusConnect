using CampusConnect.Data;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using CampusConnect.Services.Events;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Services;

public sealed class BookingService(ApplicationDbContext db, IApplicationEventPublisher eventPublisher) : IBookingService
{
    public async Task<BookingResult> ReserveAsync(
        int sessionId,
        string memberId,
        CancellationToken cancellationToken = default)
    {
        var session = await db.SportsSessions
            .Include(item => item.Reservations)
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        if (session is null || session.IsCancelled || session.StartsAtUtc <= DateTime.UtcNow)
        {
            return new(false, "Cette séance n'est plus disponible.");
        }

        var activeSubscription = await db.MemberSubscriptions
            .AnyAsync(subscription =>
                subscription.MemberId == memberId &&
                subscription.Status == MembershipStatus.Active &&
                subscription.ExpiresAtUtc > DateTime.UtcNow,
                cancellationToken);

        if (!activeSubscription)
        {
            return new(false, "Un abonnement actif est nécessaire pour réserver une séance.");
        }

        var existing = session.Reservations.FirstOrDefault(reservation => reservation.MemberId == memberId);
        if (existing is { Status: ReservationStatus.Reserved or ReservationStatus.Present })
        {
            return new(false, "Vous êtes déjà inscrit à cette séance.");
        }

        var activeBookings = session.Reservations.Count(reservation => reservation.Status != ReservationStatus.Cancelled);
        if (activeBookings >= session.Capacity)
        {
            return new(false, "Cette séance est complète.");
        }

        if (existing is not null)
        {
            existing.Status = ReservationStatus.Reserved;
            existing.ReservedAtUtc = DateTime.UtcNow;
        }
        else
        {
            existing = new Reservation { SessionId = sessionId, MemberId = memberId };
            db.Reservations.Add(existing);
        }

        await db.SaveChangesAsync(cancellationToken);
        await eventPublisher.PublishAsync(new BookingCreatedEvent(session.CoachId, session.Title), cancellationToken);

        return new(true, "Votre place est réservée.", existing);
    }

    public async Task<BookingResult> CancelAsync(
        int reservationId,
        string memberId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await db.Reservations
            .Include(item => item.Session)
            .FirstOrDefaultAsync(item => item.Id == reservationId && item.MemberId == memberId, cancellationToken);

        if (reservation is null || reservation.Status != ReservationStatus.Reserved)
        {
            return new(false, "Cette réservation ne peut pas être annulée.");
        }

        if (reservation.Session.StartsAtUtc <= DateTime.UtcNow)
        {
            return new(false, "Une séance commencée ou passée ne peut pas être annulée.");
        }

        reservation.Status = ReservationStatus.Cancelled;
        await db.SaveChangesAsync(cancellationToken);
        await eventPublisher.PublishAsync(
            new BookingCancelledEvent(reservation.Session.CoachId, reservation.Session.Title),
            cancellationToken);

        return new(true, "Votre réservation a été annulée.");
    }
}
