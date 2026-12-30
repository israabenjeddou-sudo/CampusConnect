using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Models.Entities;

public sealed class SportsSession
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Category { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    public DateTime StartsAtUtc { get; set; }

    [Range(15, 360)]
    public int DurationMinutes { get; set; } = 60;

    [Required, StringLength(100)]
    public string Room { get; set; } = string.Empty;

    [Range(1, 200)]
    public int Capacity { get; set; }

    public string CoachId { get; set; } = string.Empty;
    public User Coach { get; set; } = null!;
    public bool IsCancelled { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = [];
}
