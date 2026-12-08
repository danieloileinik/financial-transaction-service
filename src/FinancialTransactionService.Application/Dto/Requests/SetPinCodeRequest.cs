namespace FinancialTransactionService.Application.Dto.Requests;

public record SetPinCodeRequest(string Pin, string? CurrentPin = null);
