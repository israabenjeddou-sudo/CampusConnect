using CampusConnect.Models.Enums;

namespace CampusConnect.Services;

public interface IPaymentMethodStrategy
{
    PaymentMethod Method { get; }
    string CreateReference();
}
