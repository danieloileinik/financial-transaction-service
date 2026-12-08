using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Errors;

namespace FinancialTransactionService.Application.UseCases.Accounts;

public class DeleteAccountHandler(IAccountRepository accountRepository)
{
    public async Task<ErrorOr<Success>> Execute(Guid accountId, CancellationToken ct = default)
    {
        return await accountRepository.DeleteAsync(accountId, ct)
            ? Result.Success
            : AccountErrors.NotFound(accountId);
    }
}
