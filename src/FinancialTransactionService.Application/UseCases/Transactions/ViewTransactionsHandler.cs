using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Domain.Errors;

namespace FinancialTransactionService.Application.UseCases.Transactions;

public class ViewTransactionsHandler(IAccountQueries queries)
{
    public async Task<ErrorOr<TransactionsResponse>> Execute(
        Guid accountId,
        TransactionRequest? request = null,
        CancellationToken ct = default
    )
    {
        var range = request ?? new TransactionRequest();
        if (range.Limit is < 1 or > 100)
            return Error.Validation("History.InvalidLimit", "Limit must be between 1 and 100");

        if (range.From > range.To)
            return Error.Validation("History.InvalidRange", "From must be on or before To");

        if (
            range.BeforeTimestamp.HasValue != range.BeforeId.HasValue
            || range.BeforeId == Guid.Empty
        )
            return Error.Validation(
                "History.InvalidCursor",
                "Provide both BeforeTimestamp and a non-empty BeforeId"
            );

        var history = await queries.GetHistoryAsync(accountId, range, ct);
        return history is null
            ? AccountErrors.NotFound(accountId)
            : (ErrorOr<TransactionsResponse>)history;
    }
}
