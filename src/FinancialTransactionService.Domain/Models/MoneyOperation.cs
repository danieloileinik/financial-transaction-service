using System;

namespace FinancialTransactionService.Domain.Models;

public sealed record MoneyOperation(
    Guid Id,
    MoneyOperationType Type,
    Guid AccountId,
    Guid? ReceiverId,
    decimal Amount,
    DateTimeOffset Timestamp
)
{
    public bool Matches(MoneyOperation operation) =>
        Type == operation.Type
        && AccountId == operation.AccountId
        && ReceiverId == operation.ReceiverId
        && Amount == operation.Amount;
}
