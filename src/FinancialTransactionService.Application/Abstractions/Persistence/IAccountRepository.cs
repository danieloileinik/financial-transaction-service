using FinancialTransactionService.Domain.Models;

namespace FinancialTransactionService.Application.Abstractions.Persistence;

public interface IAccountRepository
{
    void Add(Account account);

    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);

    Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Account>> GetForTransferAsync(
        Guid sender,
        Guid receiver,
        CancellationToken ct
    );
}
