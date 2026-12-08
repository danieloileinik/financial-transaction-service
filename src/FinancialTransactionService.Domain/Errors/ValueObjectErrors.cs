using ErrorOr;

namespace FinancialTransactionService.Domain.Errors;

public static class ValueObjectErrors
{
    public static Error InvalidPinFormat =>
        Error.Validation("Pin.InvalidFormat", "Invalid pin code format");

    public static Error InvalidMoneyAmount =>
        Error.Validation(
            "Money.InvalidAmount",
            "The amount is out of range or has more than two decimal places"
        );

    public static Error InvalidOperationAmount =>
        Error.Validation(
            "Money.InvalidOperationAmount",
            "The operation amount must be between 0.01 and 5000000"
        );
}
