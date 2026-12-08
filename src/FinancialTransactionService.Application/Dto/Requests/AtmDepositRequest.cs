namespace FinancialTransactionService.Application.Dto.Requests;

public record AtmDepositRequest(Guid AccountId, decimal Amount);
