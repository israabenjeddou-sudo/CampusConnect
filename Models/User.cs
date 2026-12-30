using System.ComponentModel.DataAnnotations;
using CampusConnect.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace CampusConnect.Models;

public sealed class User : IdentityUser
{
    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(30)]
    public string? PhoneNumberDisplay { get; set; }

    [StringLength(500)]
    public string? CoachSpecialties { get; set; }

    [StringLength(1000)]
    public string? CoachBio { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<MemberSubscription> Subscriptions { get; set; } = [];
    public ICollection<Payment> Payments { get; set; } = [];
    public ICollection<SportsSession> CoachedSessions { get; set; } = [];
    public ICollection<Reservation> Reservations { get; set; } = [];
    public ICollection<UserNotification> Notifications { get; set; } = [];
}
