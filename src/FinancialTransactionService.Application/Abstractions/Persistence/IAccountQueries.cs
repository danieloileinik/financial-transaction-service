using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;

namespace FinancialTransactionService.Application.Abstractions.Persistence;

public interface IAccountQueries
{
    Task<BalanceResponse?> GetBalanceAsync(Guid accountId, CancellationToken ct = default);

    Task<TransactionsResponse?> GetHistoryAsync(
        Guid accountId,
        TransactionRequest? range,
        CancellationToken ct = default
    );
}
