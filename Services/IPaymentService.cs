using CampusConnect.Models.Entities;

namespace CampusConnect.Services;

public interface IPaymentService
{
    Task RecordAsync(Payment payment, string administratorId, CancellationToken cancellationToken = default);
}
