using System;
using ErrorOr;

namespace FinancialTransactionService.Domain.Errors;

public static class AccountErrors
{
    public static Error InsufficientFunds =>
        Error.Forbidden("Account.InsufficientFunds", "Insufficient funds");

    public static Error Locked => Error.Forbidden("Account.Locked", "Account is locked");

    public static Error IncorrectPassword =>
        Error.Unauthorized("Account.IncorrectPassword", "Incorrect password");

    public static Error IncorrectPin =>
        Error.Unauthorized("Account.IncorrectPin", "Incorrect pin code");

    public static Error PasswordAlreadySet =>
        Error.Conflict("Account.PasswordAlreadySet", "Use the change password endpoint");

    public static Error ConcurrentUpdate =>
        Error.Conflict(
            "Account.ConcurrentUpdate",
            "The account changed during the operation. Retry the request."
        );

    public static Error NotFound(Guid id)
    {
        return Error.NotFound("Account.NotFound", $"Account with ID:{id} not found");
    }
}
