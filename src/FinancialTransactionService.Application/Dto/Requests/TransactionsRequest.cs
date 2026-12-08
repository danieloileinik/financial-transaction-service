namespace FinancialTransactionService.Application.Dto.Requests;

public record TransactionRequest(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Limit = 50,
    DateTimeOffset? BeforeTimestamp = null,
    Guid? BeforeId = null
);
