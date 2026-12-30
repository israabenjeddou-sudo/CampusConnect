using CampusConnect.Models.Enums;

namespace CampusConnect.Services;

public sealed class CashPaymentStrategy : IPaymentMethodStrategy
{
    public PaymentMethod Method => PaymentMethod.Cash;
    public string CreateReference() => $"CC-CASH-{Guid.NewGuid():N}";
}

public sealed class CardPaymentStrategy : IPaymentMethodStrategy
{
    public PaymentMethod Method => PaymentMethod.Card;
    public string CreateReference() => $"CC-CARD-{Guid.NewGuid():N}";
}

public sealed class BankTransferPaymentStrategy : IPaymentMethodStrategy
{
    public PaymentMethod Method => PaymentMethod.BankTransfer;
    public string CreateReference() => $"CC-BANK-{Guid.NewGuid():N}";
}
