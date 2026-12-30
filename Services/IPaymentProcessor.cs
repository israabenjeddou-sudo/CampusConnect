using CampusConnect.Models.Entities;

namespace CampusConnect.Services;

public interface IPaymentProcessor
{
    Task RecordAsync(Payment payment, string administratorId, CancellationToken cancellationToken = default);
}
