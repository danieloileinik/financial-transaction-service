using ErrorOr;
using FinancialTransactionService.Domain.Models;

namespace FinancialTransactionService.Application.Abstractions.Persistence;

public interface IMoneyOperationExecutor
{
    Task<ErrorOr<Success>> ExecuteAsync(
        MoneyOperation operation,
        Func<CancellationToken, Task<ErrorOr<Success>>> apply,
        CancellationToken ct
    );
}
