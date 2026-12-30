using System.Security.Claims;
using CampusConnect.Data;
using CampusConnect.Models;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using CampusConnect.Models.ViewModels;
using CampusConnect.Services;
using CampusConnect.Services.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Controllers;

[Authorize(Roles = Roles.Member)]
public sealed class MemberController(
    ApplicationDbContext db,
    UserManager<User> userManager,
    IBookingService bookingService,
    IApplicationEventPublisher eventPublisher) : Controller
{
    public async Task<IActionResult> Index()
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;
        var member = await userManager.FindByIdAsync(memberId);
        if (member is null)
        {
            return Challenge();
        }

        var subscription = await db.MemberSubscriptions
            .Include(item => item.Plan)
            .Where(item => item.MemberId == memberId &&
                item.Status == MembershipStatus.Active &&
                item.ExpiresAtUtc > now)
            .OrderByDescending(item => item.ExpiresAtUtc)
            .FirstOrDefaultAsync();
        var bookings = await db.Reservations
            .CountAsync(item => item.MemberId == memberId &&
                item.Status == ReservationStatus.Reserved &&
                item.Session.StartsAtUtc >= now &&
                !item.Session.IsCancelled);
        var payments = await db.Payments
            .Where(item => item.MemberId == memberId)
            .SumAsync(item => (decimal?)item.Amount) ?? 0;
        var sessions = await db.SportsSessions
            .Include(session => session.Coach)
            .Where(session => !session.IsCancelled &&
                session.StartsAtUtc >= now &&
                !session.Reservations.Any(reservation => reservation.MemberId == memberId &&
                    reservation.Status != ReservationStatus.Cancelled))
            .OrderBy(session => session.StartsAtUtc)
            .Take(4)
            .ToListAsync();
        var recentNotifications = await db.UserNotifications
            .Where(item => item.UserId == memberId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(5)
            .ToListAsync();

        return View(new MemberDashboardViewModel
        {
            Member = member,
            CurrentSubscription = subscription,
            UpcomingBookings = bookings,
            TotalPaid = payments,
            UpcomingSessions = sessions,
            RecentNotifications = recentNotifications
        });
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var member = await userManager.GetUserAsync(User);
        if (member is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel
        {
            FirstName = member.FirstName,
            LastName = member.LastName,
            Email = member.Email ?? string.Empty,
            PhoneNumber = member.PhoneNumberDisplay ?? member.PhoneNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        ModelState.Remove(nameof(model.CoachSpecialties));
        ModelState.Remove(nameof(model.CoachBio));
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var member = await userManager.GetUserAsync(User);
        if (member is null)
        {
            return Challenge();
        }

        member.FirstName = model.FirstName.Trim();
        member.LastName = model.LastName.Trim();
        member.PhoneNumber = model.PhoneNumber?.Trim();
        member.PhoneNumberDisplay = model.PhoneNumber?.Trim();
        var result = await userManager.UpdateAsync(member);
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
    public async Task<IActionResult> Subscriptions()
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        ViewBag.Plans = await db.MembershipPlans
            .Where(plan => plan.IsActive)
            .OrderBy(plan => plan.MonthlyPrice)
            .ToListAsync();
        var subscriptions = await db.MemberSubscriptions
            .Include(subscription => subscription.Plan)
            .Where(subscription => subscription.MemberId == memberId)
            .OrderByDescending(subscription => subscription.StartsAtUtc)
            .ToListAsync();
        return View(subscriptions);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestSubscription(int planId)
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var plan = await db.MembershipPlans
            .FirstOrDefaultAsync(item => item.Id == planId && item.IsActive);
        if (plan is null)
        {
            return NotFound();
        }

        var hasActive = await db.MemberSubscriptions.AnyAsync(item =>
            item.MemberId == memberId &&
            item.Status == MembershipStatus.Active &&
            item.ExpiresAtUtc > DateTime.UtcNow);
        if (hasActive)
        {
            TempData["Error"] = "Vous avez déjà un abonnement actif. Contactez l'administration pour le renouveler.";
            return RedirectToAction(nameof(Subscriptions));
        }

        var hasPending = await db.MemberSubscriptions.AnyAsync(item =>
            item.MemberId == memberId &&
            item.PlanId == planId &&
            item.Status == MembershipStatus.Pending);
        if (hasPending)
        {
            TempData["Error"] = "Votre demande pour ce forfait est déjà en attente de paiement.";
            return RedirectToAction(nameof(Subscriptions));
        }

        var subscription = new MemberSubscription
        {
            MemberId = memberId,
            PlanId = planId,
            StartsAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow,
            Status = MembershipStatus.Pending
        };
        db.MemberSubscriptions.Add(subscription);
        await db.SaveChangesAsync();

        await eventPublisher.PublishAsync(new SubscriptionRequestedEvent(plan.Name));
        TempData["Success"] = "Demande enregistrée. L'abonnement sera activé après validation du paiement par l'administration.";
        return RedirectToAction(nameof(Subscriptions));
    }

    [HttpGet]
    public async Task<IActionResult> Sessions()
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;
        var sessions = await db.SportsSessions
            .Include(session => session.Coach)
            .Include(session => session.Reservations)
            .Where(session => !session.IsCancelled && session.StartsAtUtc >= now)
            .OrderBy(session => session.StartsAtUtc)
            .ToListAsync();
        var reservedIds = sessions
            .Where(session => session.Reservations.Any(reservation =>
                reservation.MemberId == memberId &&
                reservation.Status == ReservationStatus.Reserved))
            .Select(session => session.Id)
            .ToHashSet();
        var hasSubscription = await db.MemberSubscriptions.AnyAsync(subscription =>
            subscription.MemberId == memberId &&
            subscription.Status == MembershipStatus.Active &&
            subscription.ExpiresAtUtc > now);
        return View(new MemberSessionsViewModel
        {
            Sessions = sessions,
            ReservedSessionIds = reservedIds,
            HasActiveSubscription = hasSubscription
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserve(int sessionId)
    {
        var result = await bookingService.ReserveAsync(sessionId, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Sessions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelReservation(int id)
    {
        var result = await bookingService.CancelAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Reservations));
    }

    [HttpGet]
    public async Task<IActionResult> Reservations()
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var reservations = await db.Reservations
            .Include(reservation => reservation.Session)
            .ThenInclude(session => session.Coach)
            .Where(reservation => reservation.MemberId == memberId)
            .OrderByDescending(reservation => reservation.Session.StartsAtUtc)
            .ToListAsync();
        return View(reservations);
    }

    [HttpGet]
    public async Task<IActionResult> Payments()
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var payments = await db.Payments
            .Include(payment => payment.Subscription)
            .ThenInclude(subscription => subscription!.Plan)
            .Where(payment => payment.MemberId == memberId)
            .OrderByDescending(payment => payment.PaidAtUtc)
            .ToListAsync();
        return View(payments);
    }

    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var notifications = await db.UserNotifications
            .Where(item => item.UserId == memberId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(100)
            .ToListAsync();
        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var memberId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var notification = await db.UserNotifications
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == memberId);
        if (notification is null)
        {
            return NotFound();
        }

        notification.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }
}
