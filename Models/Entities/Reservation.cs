using CampusConnect.Models.Enums;

namespace CampusConnect.Models.Entities;

public sealed class Reservation
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public SportsSession Session { get; set; } = null!;
    public string MemberId { get; set; } = string.Empty;
    public User Member { get; set; } = null!;
    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;
    public ReservationStatus Status { get; set; } = ReservationStatus.Reserved;
    public DateTime? AttendanceMarkedAtUtc { get; set; }
    public string? AttendanceMarkedById { get; set; }
}
