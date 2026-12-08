using FinancialTransactionService.Application.Dto.Requests;

namespace FinancialTransactionService.Application.UseCases.Transactions.Transfer;

public record TransferRequest(Guid ReceiverId, MoneyOperationRequest Amount);
