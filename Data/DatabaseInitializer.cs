using CampusConnect.Models;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Data;

public sealed class DatabaseInitializer(
    ApplicationDbContext db,
    RoleManager<IdentityRole> roleManager,
    UserManager<User> userManager,
    IConfiguration configuration,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"Création du rôle {role}");
            }
        }

        if (!await db.MembershipPlans.AnyAsync(cancellationToken))
        {
            db.MembershipPlans.AddRange(
                new MembershipPlan { Name = "Basic", Description = "Accès à la salle et aux séances collectives.", MonthlyPrice = 59, DurationDays = 30 },
                new MembershipPlan { Name = "Premium", Description = "Salle, séances collectives et suivi personnalisé.", MonthlyPrice = 99, DurationDays = 30 },
                new MembershipPlan { Name = "VIP", Description = "Accès complet et coaching prioritaire.", MonthlyPrice = 159, DurationDays = 30 });
            await db.SaveChangesAsync(cancellationToken);
        }

        var adminEmail = configuration["BootstrapAdmin:Email"];
        var adminPassword = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            var existingAdmins = await userManager.GetUsersInRoleAsync(Roles.Administrator);
            if (existingAdmins.Count == 0)
            {
                logger.LogWarning("Aucun administrateur initial n'a été configuré. Définissez BootstrapAdmin:Email et BootstrapAdmin:Password via User Secrets ou variables d'environnement.");
            }

            return;
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new User
            {
                FirstName = "Campus",
                LastName = "Admin",
                Email = adminEmail,
                UserName = adminEmail,
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(admin, adminPassword);
            EnsureSucceeded(createResult, "Création de l'administrateur initial");
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Administrator))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, Roles.Administrator);
            EnsureSucceeded(roleResult, "Affectation du rôle Administrateur");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{operation} impossible : {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
