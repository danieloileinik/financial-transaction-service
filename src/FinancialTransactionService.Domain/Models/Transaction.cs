using System;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Domain.Models;

public abstract class Transaction(
    Guid accountId,
    Money amount,
    DateTimeOffset timestamp,
    Guid? operationId
)
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid AccountId { get; private set; } = accountId;

    public Money Amount { get; private set; } = amount;

    public DateTimeOffset Timestamp { get; private set; } = timestamp;

    public Guid? OperationId { get; private set; } = operationId;
}
