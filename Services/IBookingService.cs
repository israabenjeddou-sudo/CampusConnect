using CampusConnect.Models.Entities;

namespace CampusConnect.Services;

public interface IBookingService
{
    Task<BookingResult> ReserveAsync(int sessionId, string memberId, CancellationToken cancellationToken = default);
    Task<BookingResult> CancelAsync(int reservationId, string memberId, CancellationToken cancellationToken = default);
}

public sealed record BookingResult(bool Succeeded, string Message, Reservation? Reservation = null);
