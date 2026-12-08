using System;
using ErrorOr;
using FinancialTransactionService.Domain.Errors;

namespace FinancialTransactionService.Domain.ValueObjects;

public readonly record struct Money
{
    private const decimal MaxOperationAmount = 5_000_000m;
    private const decimal MaxStoredAmount = 9_999_999_999_999_999.99m;

    private Money(decimal amount)
    {
        Amount = amount;
    }

    public decimal Amount { get; }

    public ErrorOr<Money> DecreaseAmount(Money amount)
    {
        return Create(Amount - amount.Amount);
    }

    public ErrorOr<Money> IncreaseAmount(Money amount)
    {
        return Create(Amount + amount.Amount);
    }

    public static ErrorOr<Money> Create(decimal amount)
    {
        return amount is > MaxStoredAmount or < 0 || decimal.Round(amount, 2) != amount
            ? ValueObjectErrors.InvalidMoneyAmount
            : new Money(amount);
    }

    public static ErrorOr<Money> CreateOperationAmount(decimal amount)
    {
        return amount is <= 0 or > MaxOperationAmount
            ? ValueObjectErrors.InvalidOperationAmount
            : Create(amount);
    }

    public static Money FromStorage(decimal amount)
    {
        var money = Create(amount);
        return money.IsError
            ? throw new InvalidOperationException("Invalid stored monetary amount.")
            : money.Value;
    }
}
