using ErrorOr;

namespace FinancialTransactionService.Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    Task<ErrorOr<Success>> SaveChangesAsync(CancellationToken ct = default);
}
