using System;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Domain.Models;

public class WithdrawTransaction(
    Guid accountId,
    Money amount,
    DateTimeOffset timestamp,
    Guid? operationId = null
) : Transaction(accountId, amount, timestamp, operationId);
