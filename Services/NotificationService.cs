using CampusConnect.Data;
using CampusConnect.Models;
using CampusConnect.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Services;

public sealed class NotificationService(
    ApplicationDbContext db,
    UserManager<User> userManager) : INotificationService
{
    public async Task NotifyAsync(
        string userId,
        string title,
        string message,
        string? link = null,
        CancellationToken cancellationToken = default)
    {
        db.UserNotifications.Add(new UserNotification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Link = link,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task NotifyRoleAsync(
        string role,
        string title,
        string message,
        string? link = null,
        CancellationToken cancellationToken = default)
    {
        var users = await userManager.GetUsersInRoleAsync(role);
        foreach (var user in users.Where(user => user.IsActive))
        {
            db.UserNotifications.Add(new UserNotification
            {
                UserId = user.Id,
                Title = title,
                Message = message,
                Link = link,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        if (users.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
