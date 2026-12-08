namespace FinancialTransactionService.Application.Dto.Responses;

public record TransactionsResponse(
    IReadOnlyList<TransactionsResponse.TransactionResponse> Transactions,
    TransactionsResponse.Cursor? NextCursor = null
)
{
    public record TransactionResponse(
        string Type,
        decimal Amount,
        DateTimeOffset Timestamp,
        Guid Id,
        Guid? OperationId
    );

    public record Cursor(DateTimeOffset Timestamp, Guid Id);
}
