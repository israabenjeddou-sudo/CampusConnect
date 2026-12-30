using CampusConnect.Models;
using CampusConnect.Models.Entities;
using CampusConnect.Models.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace CampusConnect.Services;

public sealed class PaymentServiceProxy(
    IPaymentProcessor target,
    IHttpContextAccessor httpContextAccessor,
    UserManager<User> userManager,
    ILogger<PaymentServiceProxy> logger) : IPaymentService
{
    public async Task RecordAsync(
        Payment payment,
        string administratorId,
        CancellationToken cancellationToken = default)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        var administrator = principal?.Identity?.IsAuthenticated == true
            ? await userManager.GetUserAsync(principal)
            : null;

        if (administrator is null ||
            !administrator.IsActive ||
            !await userManager.IsInRoleAsync(administrator, Roles.Administrator) ||
            !string.Equals(administrator.Id, administratorId, StringComparison.Ordinal))
        {
            logger.LogWarning("Payment recording blocked by the payment protection proxy.");
            throw new UnauthorizedAccessException(
                "Seul l'administrateur actif connecté peut enregistrer un paiement.");
        }

        await target.RecordAsync(payment, administrator.Id, cancellationToken);
    }
}
