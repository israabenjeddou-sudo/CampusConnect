namespace CampusConnect.Services;

public interface IUserNotificationService
{
    Task NotifyAsync(string userId, string title, string message, string? link = null, CancellationToken cancellationToken = default);
}

public interface IRoleNotificationService
{
    Task NotifyRoleAsync(string role, string title, string message, string? link = null, CancellationToken cancellationToken = default);
}

public interface INotificationService : IUserNotificationService, IRoleNotificationService;
