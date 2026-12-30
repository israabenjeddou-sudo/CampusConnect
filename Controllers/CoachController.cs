using System.Security.Claims;
using CampusConnect.Data;
using CampusConnect.Models;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using CampusConnect.Models.ViewModels;
using CampusConnect.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Controllers;

[Authorize(Roles = Roles.Coach)]
public sealed class CoachController(
    ApplicationDbContext db,
    UserManager<User> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var coachId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;
        var sessions = await LoadSessions(coachId)
            .Where(session => session.StartsAtUtc >= now)
            .Take(6)
            .ToListAsync();
        var sessionIds = sessions.Select(session => session.Id).ToArray();
        var memberCount = await db.Reservations
            .Where(reservation => sessionIds.Contains(reservation.SessionId) &&
                reservation.Status != ReservationStatus.Cancelled)
            .Select(reservation => reservation.MemberId)
            .Distinct()
            .CountAsync();
        var notificationsList = await LoadNotifications(coachId).Take(5).ToListAsync();
        var presentToday = await db.Reservations
            .Where(reservation => reservation.Session.CoachId == coachId &&
                reservation.Session.StartsAtUtc.Date == now.Date &&
                reservation.Status == ReservationStatus.Present)
            .CountAsync();

        return View(new CoachDashboardViewModel
        {
            UpcomingSessions = sessions.Count,
            Members = memberCount,
            PresentToday = presentToday,
            Sessions = sessions,
            Notifications = notificationsList
        });
    }

    [HttpGet]
    public async Task<IActionResult> Planning(string viewMode = "week", int offset = 0)
    {
        viewMode = viewMode is "day" or "week" or "month" ? viewMode : "week";
        var today = DateTime.Today;
        var periodStart = viewMode switch
        {
            "day" => today.AddDays(offset),
            "month" => new DateTime(today.Year, today.Month, 1).AddMonths(offset),
            _ => today.AddDays(-(((int)today.DayOfWeek + 6) % 7) + offset * 7)
        };
        var daysCount = viewMode switch
        {
            "day" => 1,
            "month" => DateTime.DaysInMonth(periodStart.Year, periodStart.Month),
            _ => 7
        };
        var periodEnd = periodStart.AddDays(daysCount);
        var startUtc = DateTime.SpecifyKind(periodStart, DateTimeKind.Local).ToUniversalTime();
        var endUtc = DateTime.SpecifyKind(periodEnd, DateTimeKind.Local).ToUniversalTime();
        var sessions = await LoadSessions(User.FindFirstValue(ClaimTypes.NameIdentifier)!)
            .Where(session => !session.IsCancelled &&
                session.StartsAtUtc >= startUtc &&
                session.StartsAtUtc < endUtc)
            .OrderBy(session => session.StartsAtUtc)
            .ToListAsync();
        var days = Enumerable.Range(0, daysCount)
            .Select(index =>
            {
                var date = periodStart.AddDays(index);
                var daySessions = sessions
                    .Where(session => session.StartsAtUtc.ToLocalTime().Date == date.Date)
                    .ToList();
                return new CalendarDayViewModel { Date = date, Sessions = daySessions };
            })
            .ToList();

        return View(new CoachPlanningViewModel
        {
            ViewMode = viewMode,
            Offset = offset,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Days = days,
            Sessions = sessions
        });
    }

    [HttpGet]
    public async Task<IActionResult> Sessions() => View(await LoadSessions(User.FindFirstValue(ClaimTypes.NameIdentifier)!)
        .Where(session => !session.IsCancelled)
        .OrderBy(session => session.StartsAtUtc)
        .ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Members()
    {
        var coachId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var members = await db.Reservations
            .Where(reservation => reservation.Session.CoachId == coachId &&
                reservation.Status != ReservationStatus.Cancelled)
            .Select(reservation => reservation.Member)
            .Distinct()
            .OrderBy(member => member.LastName)
            .ThenBy(member => member.FirstName)
            .ToListAsync();
        return View(members);
    }

    [HttpGet]
    public async Task<IActionResult> Attendance(int? sessionId)
    {
        var coachId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var sessions = await LoadSessions(coachId)
            .Where(session => !session.IsCancelled && session.StartsAtUtc <= DateTime.UtcNow.AddDays(30))
            .OrderByDescending(session => session.StartsAtUtc)
            .ToListAsync();
        if (sessions.Count == 0)
        {
            return View(new AttendanceViewModel());
        }

        var selected = sessions.FirstOrDefault(session => session.Id == sessionId) ?? sessions[0];
        var reservations = await db.Reservations
            .Include(reservation => reservation.Member)
                .ThenInclude(member => member.Subscriptions)
                .ThenInclude(subscription => subscription.Plan)
            .Where(reservation => reservation.SessionId == selected.Id &&
                reservation.Status != ReservationStatus.Cancelled)
            .OrderBy(reservation => reservation.Member.LastName)
            .ToListAsync();

        return View(new AttendanceViewModel
        {
            SessionId = selected.Id,
            SessionTitle = selected.Title,
            StartsAt = selected.StartsAtUtc,
            Sessions = sessions.Select(session => new SelectListItem(
                $"{session.StartsAtUtc.ToLocalTime():dd/MM HH:mm} · {session.Title}",
                session.Id.ToString(),
                session.Id == selected.Id)).ToList(),
            Entries = reservations.Select(reservation => new AttendanceEntryViewModel
            {
                ReservationId = reservation.Id,
                MemberName = $"{reservation.Member.FirstName} {reservation.Member.LastName}",
                PlanName = reservation.Member.Subscriptions
                    .OrderByDescending(subscription => subscription.ExpiresAtUtc)
                    .Select(subscription => subscription.Plan.Name)
                    .FirstOrDefault() ?? "Sans abonnement",
                Present = reservation.Status == ReservationStatus.Present
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Attendance(AttendanceViewModel model)
    {
        var coachId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var ownsSession = await db.SportsSessions.AnyAsync(session =>
            session.Id == model.SessionId && session.CoachId == coachId && !session.IsCancelled);
        if (!ownsSession)
        {
            return NotFound();
        }

        var reservationIds = model.Entries.Select(entry => entry.ReservationId).Distinct().ToArray();
        if (reservationIds.Length != model.Entries.Count)
        {
            return BadRequest();
        }

        var reservations = await db.Reservations
            .Where(reservation => reservation.SessionId == model.SessionId &&
                reservationIds.Contains(reservation.Id) &&
                reservation.Status != ReservationStatus.Cancelled)
            .ToListAsync();
        if (reservations.Count != reservationIds.Length)
        {
            return BadRequest();
        }

        var entries = model.Entries.ToDictionary(entry => entry.ReservationId);
        foreach (var reservation in reservations)
        {
            reservation.Status = entries[reservation.Id].Present
                ? ReservationStatus.Present
                : ReservationStatus.Absent;
            reservation.AttendanceMarkedAtUtc = DateTime.UtcNow;
            reservation.AttendanceMarkedById = coachId;
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Les présences ont été enregistrées.";
        return RedirectToAction(nameof(Attendance), new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumberDisplay ?? user.PhoneNumber,
            CoachSpecialties = user.CoachSpecialties,
            CoachBio = user.CoachBio
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.PhoneNumberDisplay = model.PhoneNumber?.Trim();
        user.CoachSpecialties = model.CoachSpecialties?.Trim();
        user.CoachBio = model.CoachBio?.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        TempData["Success"] = "Votre profil a été mis à jour.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        var coachId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await LoadNotifications(coachId).Take(100).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var coachId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var notification = await db.UserNotifications
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == coachId);
        if (notification is null)
        {
            return NotFound();
        }

        notification.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }

    private IQueryable<SportsSession> LoadSessions(string coachId) =>
        db.SportsSessions
            .Where(session => session.CoachId == coachId)
            .Include(session => session.Reservations)
            .ThenInclude(reservation => reservation.Member);

    private IQueryable<UserNotification> LoadNotifications(string userId) =>
        db.UserNotifications
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAtUtc);
}
