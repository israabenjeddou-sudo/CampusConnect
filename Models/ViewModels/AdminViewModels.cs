using System.ComponentModel.DataAnnotations;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusConnect.Models.ViewModels;

public sealed class AdminDashboardViewModel
{
    public int Members { get; init; }
    public int Coaches { get; init; }
    public int UpcomingSessions { get; init; }
    public int ActiveReservations { get; init; }
    public decimal RevenueThisMonth { get; init; }
    public IReadOnlyList<Payment> RecentPayments { get; init; } = [];
    public IReadOnlyList<UserNotification> RecentNotifications { get; init; } = [];
}

public sealed class UserFormViewModel
{
    public string? Id { get; set; }

    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }

    [StringLength(100, MinimumLength = 10),
     RegularExpression(
         @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9]).{10,100}$",
         ErrorMessage = "Le mot de passe doit contenir 10 caractères, une majuscule, une minuscule, un chiffre et un symbole."),
     DataType(DataType.Password)]
    public string? Password { get; set; }

    [StringLength(500)]
    public string? CoachSpecialties { get; set; }

    [StringLength(1000)]
    public string? CoachBio { get; set; }
}

public sealed class PlanFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(30)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal MonthlyPrice { get; set; }

    [Range(1, 3650)]
    public int DurationDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;
    public IReadOnlyList<MembershipPlan> Plans { get; set; } = [];
}

public sealed class SessionFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Category { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime StartsAt { get; set; } = DateTime.Today.AddDays(1).AddHours(10);

    [Range(15, 360)]
    public int DurationMinutes { get; set; } = 60;

    [Required, StringLength(100)]
    public string Room { get; set; } = string.Empty;

    [Range(1, 200)]
    public int Capacity { get; set; } = 12;

    [Required]
    public string CoachId { get; set; } = string.Empty;

    public IReadOnlyList<SelectListItem> Coaches { get; set; } = [];
    public IReadOnlyList<SportsSession> Sessions { get; set; } = [];
}

public sealed class PaymentFormViewModel
{
    [Required]
    public string MemberId { get; set; } = string.Empty;

    public int? SubscriptionId { get; set; }

    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    [Required, EnumDataType(typeof(PaymentMethod))]
    public PaymentMethod Method { get; set; }

    [StringLength(100)]
    public string? Reference { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public IReadOnlyList<SelectListItem> Members { get; set; } = [];
    public IReadOnlyList<SelectListItem> PendingSubscriptions { get; set; } = [];
}

public sealed class AttendanceViewModel
{
    public int SessionId { get; set; }
    public string SessionTitle { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public IReadOnlyList<SelectListItem> Sessions { get; set; } = [];
    public List<AttendanceEntryViewModel> Entries { get; set; } = [];
}

public sealed class AttendanceEntryViewModel
{
    public int ReservationId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public bool Present { get; set; }
}

public sealed class MemberDashboardViewModel
{
    public User Member { get; init; } = null!;
    public MemberSubscription? CurrentSubscription { get; init; }
    public int UpcomingBookings { get; init; }
    public decimal TotalPaid { get; init; }
    public IReadOnlyList<SportsSession> UpcomingSessions { get; init; } = [];
    public IReadOnlyList<UserNotification> RecentNotifications { get; init; } = [];
}

public sealed class ProfileViewModel
{
    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }

    [StringLength(500)]
    public string? CoachSpecialties { get; set; }

    [StringLength(1000)]
    public string? CoachBio { get; set; }

    public string Email { get; set; } = string.Empty;
}

public sealed class CoachDashboardViewModel
{
    public int UpcomingSessions { get; init; }
    public int Members { get; init; }
    public int PresentToday { get; init; }
    public IReadOnlyList<SportsSession> Sessions { get; init; } = [];
    public IReadOnlyList<UserNotification> Notifications { get; init; } = [];
}

public sealed class CoachPlanningViewModel
{
    public string ViewMode { get; init; } = "week";
    public int Offset { get; init; }
    public DateTime PeriodStart { get; init; }
    public DateTime PeriodEnd { get; init; }
    public IReadOnlyList<CalendarDayViewModel> Days { get; init; } = [];
    public IReadOnlyList<SportsSession> Sessions { get; init; } = [];
}

public sealed class CalendarDayViewModel
{
    public DateTime Date { get; init; }
    public IReadOnlyList<SportsSession> Sessions { get; init; } = [];
}

public sealed class MemberSessionsViewModel
{
    public IReadOnlyList<SportsSession> Sessions { get; init; } = [];
    public HashSet<int> ReservedSessionIds { get; init; } = [];
    public bool HasActiveSubscription { get; init; }
}

public sealed record MonthlyReportRow(string Month, decimal Revenue, int NewMembers, int Reservations);
