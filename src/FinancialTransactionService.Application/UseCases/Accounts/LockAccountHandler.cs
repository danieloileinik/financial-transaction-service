using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Errors;

namespace FinancialTransactionService.Application.UseCases.Accounts;

public class LockAccountHandler(IAccountRepository accountRepository, IUnitOfWork unitOfWork)
{
    public Task<ErrorOr<Success>> Lock(Guid accountId, CancellationToken ct = default) =>
        SetLocked(accountId, true, ct);

    public Task<ErrorOr<Success>> Unlock(Guid accountId, CancellationToken ct = default) =>
        SetLocked(accountId, false, ct);

    private async Task<ErrorOr<Success>> SetLocked(
        Guid accountId,
        bool locked,
        CancellationToken ct
    )
    {
        var account = await accountRepository.GetByIdAsync(accountId, ct);
        if (account is null)
            return AccountErrors.NotFound(accountId);

        if (locked)
            account.Lock();
        else
            account.Unlock();

        return await unitOfWork.SaveChangesAsync(ct);
    }
}
