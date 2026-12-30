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

[Authorize(Roles = Roles.Administrator)]
public sealed class AdminController(
    ApplicationDbContext db,
    UserManager<User> userManager,
    IUserNotificationService notifications,
    IAuditService auditService,
    IPaymentService paymentService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var members = await userManager.GetUsersInRoleAsync(Roles.Member);
        var coaches = await userManager.GetUsersInRoleAsync(Roles.Coach);
        var model = new AdminDashboardViewModel
        {
            Members = members.Count(user => user.IsActive),
            Coaches = coaches.Count(user => user.IsActive),
            UpcomingSessions = await db.SportsSessions.CountAsync(session =>
                !session.IsCancelled && session.StartsAtUtc >= now),
            ActiveReservations = await db.Reservations.CountAsync(reservation =>
                reservation.Status == ReservationStatus.Reserved &&
                reservation.Session.StartsAtUtc >= now &&
                !reservation.Session.IsCancelled),
            RevenueThisMonth = await db.Payments
                .Where(payment => payment.PaidAtUtc >= monthStart)
                .SumAsync(payment => (decimal?)payment.Amount) ?? 0,
            RecentPayments = await db.Payments
                .Include(payment => payment.Member)
                .OrderByDescending(payment => payment.PaidAtUtc)
                .Take(6)
                .ToListAsync(),
            RecentNotifications = await db.UserNotifications
                .Where(notification => notification.UserId == userManager.GetUserId(User))
                .OrderByDescending(notification => notification.CreatedAtUtc)
                .Take(5)
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Members()
    {
        var users = await userManager.GetUsersInRoleAsync(Roles.Member);
        return View(users.OrderBy(user => user.LastName).ThenBy(user => user.FirstName).ToList());
    }

    [HttpGet]
    public IActionResult CreateMember() => View("UserForm", new UserFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMember(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Un mot de passe provisoire est obligatoire.");
        }

        if (!ModelState.IsValid)
        {
            return View("UserForm", model);
        }

        var member = new User
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email.Trim(),
            UserName = model.Email.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            PhoneNumberDisplay = model.PhoneNumber?.Trim(),
            EmailConfirmed = true
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await userManager.CreateAsync(member, model.Password!);
        if (result.Succeeded)
        {
            result = await userManager.AddToRoleAsync(member, Roles.Member);
        }

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            AddIdentityErrors(result);
            return View("UserForm", model);
        }

        await notifications.NotifyAsync(
            member.Id,
            "Bienvenue sur GymConnect",
            "Votre compte membre a été créé. Choisissez un abonnement pour réserver vos séances.",
            "/Member/Subscriptions");
        await transaction.CommitAsync();
        TempData["Success"] = "Le compte membre a été créé.";
        return RedirectToAction(nameof(Members));
    }

    [HttpGet]
    public async Task<IActionResult> EditMember(string id)
    {
        var user = await FindUserInRoleAsync(id, Roles.Member);
        return user is null
            ? NotFound()
            : View("UserForm", new UserFormViewModel
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumberDisplay ?? user.PhoneNumber
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMember(string id, UserFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        ModelState.Remove(nameof(model.Password));
        if (!ModelState.IsValid)
        {
            return View("UserForm", model);
        }

        var user = await FindUserInRoleAsync(id, Roles.Member);
        if (user is null)
        {
            return NotFound();
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.PhoneNumberDisplay = model.PhoneNumber?.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View("UserForm", model);
        }

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            result = await userManager.ResetPasswordAsync(user, token, model.Password);
            if (!result.Succeeded)
            {
                AddIdentityErrors(result);
                return View("UserForm", model);
            }
        }

        TempData["Success"] = "Le membre a été modifié.";
        return RedirectToAction(nameof(Members));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleMember(string id)
    {
        var member = await FindUserInRoleAsync(id, Roles.Member);
        if (member is null)
        {
            return NotFound();
        }

        member.IsActive = !member.IsActive;
        if (!member.IsActive && userManager.GetUserId(User) == member.Id)
        {
            return BadRequest();
        }

        var result = await userManager.UpdateAsync(member);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Members));
        }

        TempData["Success"] = member.IsActive ? "Le membre est réactivé." : "Le membre est désactivé.";
        return RedirectToAction(nameof(Members));
    }

    [HttpGet]
    public async Task<IActionResult> Coaches()
    {
        var coaches = await userManager.GetUsersInRoleAsync(Roles.Coach);
        return View(coaches.OrderBy(user => user.LastName).ThenBy(user => user.FirstName).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> AuditTrail()
    {
        var entries = await db.AuditLogs
            .Where(log => log.Action.StartsWith("Coach"))
            .OrderByDescending(log => log.OccurredAtUtc)
            .Take(200)
            .ToListAsync();
        return View(entries);
    }

    [HttpGet]
    public IActionResult CreateCoach() => View("CoachForm", new UserFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCoach(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Un mot de passe provisoire est obligatoire.");
        }

        if (!ModelState.IsValid)
        {
            return View("CoachForm", model);
        }

        var coach = new User
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email.Trim(),
            UserName = model.Email.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            PhoneNumberDisplay = model.PhoneNumber?.Trim(),
            CoachSpecialties = model.CoachSpecialties?.Trim(),
            CoachBio = model.CoachBio?.Trim(),
            EmailConfirmed = true
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await userManager.CreateAsync(coach, model.Password!);
        if (result.Succeeded)
        {
            result = await userManager.AddToRoleAsync(coach, Roles.Coach);
        }

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            AddIdentityErrors(result);
            return View("CoachForm", model);
        }

        await auditService.RecordAsync(
            userManager.GetUserId(User)!,
            User.Identity?.Name ?? "Administrateur",
            "CoachCreated",
            nameof(User),
            coach.Id,
            "Création du compte coach et affectation du rôle Coach.",
            HttpContext.TraceIdentifier);
        await transaction.CommitAsync();

        await notifications.NotifyAsync(coach.Id, "Bienvenue, Coach", "Votre espace coach est prêt.", "/Coach");
        TempData["Success"] = "Le compte coach a été créé.";
        return RedirectToAction(nameof(Coaches));
    }

    [HttpGet]
    public async Task<IActionResult> EditCoach(string id)
    {
        var coach = await FindUserInRoleAsync(id, Roles.Coach);
        return coach is null
            ? NotFound()
            : View("CoachForm", new UserFormViewModel
            {
                Id = coach.Id,
                FirstName = coach.FirstName,
                LastName = coach.LastName,
                Email = coach.Email ?? string.Empty,
                PhoneNumber = coach.PhoneNumberDisplay ?? coach.PhoneNumber,
                CoachSpecialties = coach.CoachSpecialties,
                CoachBio = coach.CoachBio
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCoach(string id, UserFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        ModelState.Remove(nameof(model.Password));
        if (!ModelState.IsValid)
        {
            return View("CoachForm", model);
        }

        var coach = await FindUserInRoleAsync(id, Roles.Coach);
        if (coach is null)
        {
            return NotFound();
        }

        var firstName = model.FirstName.Trim();
        var lastName = model.LastName.Trim();
        var email = model.Email.Trim();
        var phoneNumber = model.PhoneNumber?.Trim();
        var specialties = model.CoachSpecialties?.Trim();
        var bio = model.CoachBio?.Trim();
        var changedFields = new List<string>();
        if (coach.FirstName != firstName) changedFields.Add("Prénom");
        if (coach.LastName != lastName) changedFields.Add("Nom");
        if (coach.Email != email) changedFields.Add("Adresse e-mail");
        if (coach.PhoneNumberDisplay != phoneNumber) changedFields.Add("Téléphone");
        if (coach.CoachSpecialties != specialties) changedFields.Add("Spécialités");
        if (coach.CoachBio != bio) changedFields.Add("Présentation");

        await using var transaction = await db.Database.BeginTransactionAsync();
        coach.FirstName = firstName;
        coach.LastName = lastName;
        coach.Email = email;
        coach.UserName = email;
        coach.PhoneNumber = phoneNumber;
        coach.PhoneNumberDisplay = phoneNumber;
        coach.CoachSpecialties = specialties;
        coach.CoachBio = bio;
        var result = await userManager.UpdateAsync(coach);
        if (result.Succeeded && !string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(coach);
            result = await userManager.ResetPasswordAsync(coach, token, model.Password);
            if (result.Succeeded)
            {
                changedFields.Add("Mot de passe");
            }
        }

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            AddIdentityErrors(result);
            return View("CoachForm", model);
        }

        await auditService.RecordAsync(
            userManager.GetUserId(User)!,
            User.Identity?.Name ?? "Administrateur",
            "CoachUpdated",
            nameof(User),
            coach.Id,
            changedFields.Count == 0
                ? "Aucun champ modifié."
                : $"Champs modifiés : {string.Join(", ", changedFields)}.",
            HttpContext.TraceIdentifier);
        await transaction.CommitAsync();

        TempData["Success"] = "Le coach a été modifié.";
        return RedirectToAction(nameof(Coaches));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCoach(string id)
    {
        var coach = await FindUserInRoleAsync(id, Roles.Coach);
        if (coach is null)
        {
            return NotFound();
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        coach.IsActive = !coach.IsActive;
        var result = await userManager.UpdateAsync(coach);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Coaches));
        }

        await auditService.RecordAsync(
            userManager.GetUserId(User)!,
            User.Identity?.Name ?? "Administrateur",
            coach.IsActive ? "CoachReactivated" : "CoachDeactivated",
            nameof(User),
            coach.Id,
            coach.IsActive ? "Compte coach réactivé." : "Compte coach désactivé.",
            HttpContext.TraceIdentifier);
        await transaction.CommitAsync();

        TempData["Success"] = coach.IsActive ? "Le coach est réactivé." : "Le coach est désactivé.";
        return RedirectToAction(nameof(Coaches));
    }

    [HttpGet]
    public async Task<IActionResult> Plans(int? id)
    {
        var selected = id is null ? null : await db.MembershipPlans.FindAsync(id.Value);
        var model = new PlanFormViewModel
        {
            Id = selected?.Id,
            Name = selected?.Name ?? string.Empty,
            Description = selected?.Description ?? string.Empty,
            MonthlyPrice = selected?.MonthlyPrice ?? 0,
            DurationDays = selected?.DurationDays ?? 30,
            IsActive = selected?.IsActive ?? true,
            Plans = await db.MembershipPlans.OrderBy(plan => plan.MonthlyPrice).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePlan(PlanFormViewModel model)
    {
        var duplicateName = !string.IsNullOrWhiteSpace(model.Name) &&
            await db.MembershipPlans.AnyAsync(plan =>
                plan.Name.ToLower() == model.Name.Trim().ToLower() &&
                plan.Id != (model.Id ?? 0));
        if (duplicateName)
        {
            ModelState.AddModelError(nameof(model.Name), "Un forfait portant ce nom existe déjà.");
        }

        if (!ModelState.IsValid)
        {
            model.Plans = await db.MembershipPlans.OrderBy(plan => plan.MonthlyPrice).ToListAsync();
            return View("Plans", model);
        }

        MembershipPlan plan;
        if (model.Id is int id)
        {
            plan = await db.MembershipPlans.FindAsync(id) ?? throw new InvalidOperationException("Forfait introuvable.");
        }
        else
        {
            plan = new MembershipPlan();
            db.MembershipPlans.Add(plan);
        }

        plan.Name = model.Name.Trim();
        plan.Description = model.Description.Trim();
        plan.MonthlyPrice = model.MonthlyPrice;
        plan.DurationDays = model.DurationDays;
        plan.IsActive = model.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = "Le forfait a été enregistré.";
        return RedirectToAction(nameof(Plans));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePlan(int id)
    {
        var plan = await db.MembershipPlans.FindAsync(id);
        if (plan is null)
        {
            return NotFound();
        }

        plan.IsActive = !plan.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = plan.IsActive ? "Le forfait est activé." : "Le forfait est désactivé.";
        return RedirectToAction(nameof(Plans));
    }

    [HttpGet]
    public async Task<IActionResult> Payments()
    {
        ViewBag.Form = await BuildPaymentFormAsync();
        var payments = await db.Payments
            .Include(payment => payment.Member)
            .Include(payment => payment.Subscription)
            .ThenInclude(subscription => subscription!.Plan)
            .OrderByDescending(payment => payment.PaidAtUtc)
            .Take(200)
            .ToListAsync();
        return View(payments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment([Bind(Prefix = "form")] PaymentFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Form = await BuildPaymentFormAsync(model);
            var payments = await db.Payments
                .Include(payment => payment.Member)
                .OrderByDescending(payment => payment.PaidAtUtc)
                .Take(200)
                .ToListAsync();
            return View("Payments", payments);
        }

        try
        {
            await paymentService.RecordAsync(new Payment
            {
                MemberId = model.MemberId,
                SubscriptionId = model.SubscriptionId,
                Amount = model.Amount,
                Method = model.Method,
                Reference = model.Reference?.Trim() ?? string.Empty,
                Note = model.Note?.Trim()
            }, userManager.GetUserId(User)!);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return await Payments();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        TempData["Success"] = "Le paiement a été enregistré.";
        return RedirectToAction(nameof(Payments));
    }

    [HttpGet]
    public async Task<IActionResult> Sessions()
    {
        var model = await BuildSessionFormAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSession(SessionFormViewModel model)
    {
        if (model.StartsAt <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.StartsAt), "La séance doit être planifiée dans le futur.");
        }

        var coach = await FindUserInRoleAsync(model.CoachId, Roles.Coach);
        if (coach is null)
        {
            ModelState.AddModelError(nameof(model.CoachId), "Sélectionnez un coach actif.");
        }

        if (!ModelState.IsValid)
        {
            model.Coaches = await BuildCoachOptionsAsync(model.CoachId);
            model.Sessions = await LoadSessionsAsync();
            return View("Sessions", model);
        }

        if (model.Id is int existingSessionId)
        {
            var bookedCount = await db.Reservations.CountAsync(reservation =>
                reservation.SessionId == existingSessionId &&
                reservation.Status != ReservationStatus.Cancelled);
            if (model.Capacity < bookedCount)
            {
                ModelState.AddModelError(nameof(model.Capacity),
                    $"La capacité ne peut pas être inférieure aux {bookedCount} réservations déjà actives.");
                model.Coaches = await BuildCoachOptionsAsync(model.CoachId);
                model.Sessions = await LoadSessionsAsync();
                return View("Sessions", model);
            }
        }

        SportsSession session;
        if (model.Id is int id)
        {
            session = await db.SportsSessions.FindAsync(id) ?? throw new InvalidOperationException("Séance introuvable.");
        }
        else
        {
            session = new SportsSession();
            db.SportsSessions.Add(session);
        }

        session.Title = model.Title.Trim();
        session.Category = model.Category.Trim();
        session.Description = model.Description.Trim();
        session.StartsAtUtc = DateTime.SpecifyKind(model.StartsAt, DateTimeKind.Local).ToUniversalTime();
        session.DurationMinutes = model.DurationMinutes;
        session.Room = model.Room.Trim();
        session.Capacity = model.Capacity;
        session.CoachId = coach!.Id;
        await db.SaveChangesAsync();
        await notifications.NotifyAsync(
            coach.Id,
            "Nouvelle séance planifiée",
            $"Vous animerez « {session.Title} » le {model.StartsAt:dd/MM à HH:mm}.",
            "/Coach/Planning");
        TempData["Success"] = "La séance a été enregistrée.";
        return RedirectToAction(nameof(Sessions));
    }

    [HttpGet]
    public async Task<IActionResult> EditSession(int id)
    {
        var session = await db.SportsSessions.FindAsync(id);
        if (session is null)
        {
            return NotFound();
        }

        return View("Sessions", await BuildSessionFormAsync(new SessionFormViewModel
        {
            Id = session.Id,
            Title = session.Title,
            Category = session.Category,
            Description = session.Description,
            StartsAt = DateTime.SpecifyKind(session.StartsAtUtc, DateTimeKind.Utc).ToLocalTime(),
            DurationMinutes = session.DurationMinutes,
            Room = session.Room,
            Capacity = session.Capacity,
            CoachId = session.CoachId
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelSession(int id)
    {
        var session = await db.SportsSessions
            .Include(item => item.Reservations)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (session is null)
        {
            return NotFound();
        }

        session.IsCancelled = true;
        foreach (var reservation in session.Reservations.Where(item => item.Status == ReservationStatus.Reserved))
        {
            reservation.Status = ReservationStatus.Cancelled;
            db.UserNotifications.Add(new UserNotification
            {
                UserId = reservation.MemberId,
                Title = "Séance annulée",
                Message = $"La séance « {session.Title} » a été annulée par l'administration.",
                Link = "/Member/Sessions"
            });
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "La séance a été annulée et les membres inscrits ont été avertis.";
        return RedirectToAction(nameof(Sessions));
    }

    [HttpGet]
    public async Task<IActionResult> Reservations()
    {
        var reservations = await db.Reservations
            .Include(reservation => reservation.Session)
            .ThenInclude(session => session.Coach)
            .Include(reservation => reservation.Member)
            .OrderByDescending(reservation => reservation.ReservedAtUtc)
            .Take(300)
            .ToListAsync();
        return View(reservations);
    }

    [HttpGet]
    public async Task<IActionResult> Reports()
    {
        var thisMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var payments = await db.Payments
            .Where(payment => payment.PaidAtUtc >= thisMonth.AddMonths(-5))
            .ToListAsync();
        var members = await userManager.GetUsersInRoleAsync(Roles.Member);
        var reservations = await db.Reservations
            .Include(reservation => reservation.Session)
            .Where(reservation => reservation.Session.StartsAtUtc >= thisMonth.AddMonths(-5))
            .ToListAsync();

        var report = Enumerable.Range(0, 6)
            .Select(offset => thisMonth.AddMonths(offset - 5))
            .Select(month => new MonthlyReportRow(
                month.ToString("MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")),
                payments.Where(payment => payment.PaidAtUtc.Year == month.Year && payment.PaidAtUtc.Month == month.Month).Sum(payment => payment.Amount),
                members.Count(member => member.CreatedAtUtc.Year == month.Year && member.CreatedAtUtc.Month == month.Month),
                reservations.Count(reservation => reservation.Session.StartsAtUtc.Year == month.Year && reservation.Session.StartsAtUtc.Month == month.Month)))
            .ToList();

        return View(report);
    }

    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        var id = userManager.GetUserId(User);
        var notifications = await db.UserNotifications
            .Where(notification => notification.UserId == id)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Take(100)
            .ToListAsync();
        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var userId = userManager.GetUserId(User);
        var notification = await db.UserNotifications.FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId);
        if (notification is null)
        {
            return NotFound();
        }

        notification.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }

    private async Task<User?> FindUserInRoleAsync(string id, string role)
    {
        var user = await userManager.FindByIdAsync(id);
        return user is not null && await userManager.IsInRoleAsync(user, role) ? user : null;
    }

    private async Task<PaymentFormViewModel> BuildPaymentFormAsync(PaymentFormViewModel? model = null)
    {
        model ??= new PaymentFormViewModel();
        var members = await userManager.GetUsersInRoleAsync(Roles.Member);
        var activeMembers = members.Where(user => user.IsActive).OrderBy(user => user.LastName).ToList();
        var subscriptions = await db.MemberSubscriptions
            .Include(subscription => subscription.Member)
            .Include(subscription => subscription.Plan)
            .Where(subscription => subscription.Status == MembershipStatus.Pending)
            .OrderBy(subscription => subscription.Member.LastName)
            .ToListAsync();

        model.Members = activeMembers.Select(user => new SelectListItem(
            $"{user.FirstName} {user.LastName} · {user.Email}", user.Id)).ToList();
        model.PendingSubscriptions = subscriptions.Select(subscription => new SelectListItem(
            $"{subscription.Member.FirstName} {subscription.Member.LastName} · {subscription.Plan.Name} · {subscription.Plan.MonthlyPrice:0.00} TND",
            subscription.Id.ToString())).ToList();
        return model;
    }

    private async Task<SessionFormViewModel> BuildSessionFormAsync(SessionFormViewModel? model = null)
    {
        model ??= new SessionFormViewModel();
        model.Coaches = await BuildCoachOptionsAsync(model.CoachId);
        model.Sessions = await LoadSessionsAsync();
        return model;
    }

    private async Task<IReadOnlyList<SelectListItem>> BuildCoachOptionsAsync(string? selectedId)
    {
        var coaches = await userManager.GetUsersInRoleAsync(Roles.Coach);
        return coaches.Where(user => user.IsActive)
            .OrderBy(user => user.LastName)
            .Select(user => new SelectListItem($"{user.FirstName} {user.LastName}", user.Id, user.Id == selectedId))
            .ToList();
    }

    private Task<List<SportsSession>> LoadSessionsAsync() =>
        db.SportsSessions
            .Include(session => session.Coach)
            .Include(session => session.Reservations)
            .OrderBy(session => session.StartsAtUtc)
            .ToListAsync();

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var message = error.Code switch
            {
                "PasswordRequiresDigit" => "Le mot de passe doit contenir au moins un chiffre.",
                "PasswordRequiresLowercase" => "Le mot de passe doit contenir au moins une lettre minuscule.",
                "PasswordRequiresUppercase" => "Le mot de passe doit contenir au moins une lettre majuscule.",
                "PasswordRequiresNonAlphanumeric" => "Le mot de passe doit contenir au moins un symbole, comme !, @, # ou $.",
                "PasswordTooShort" => "Le mot de passe doit contenir au moins 10 caractères.",
                "PasswordRequiresUniqueChars" => "Le mot de passe doit contenir suffisamment de caractères différents.",
                "DuplicateUserName" => "Cette adresse e-mail est déjà utilisée.",
                "DuplicateEmail" => "Cette adresse e-mail est déjà utilisée.",
                _ => error.Description
            };

            ModelState.AddModelError(string.Empty, message);
        }
    }
}
