namespace FinancialTransactionService.Application.Abstractions.Security;

public interface ITokenService
{
    string GenerateUserToken(Guid accountId);

    string GenerateAdminToken();

    string GenerateAtmToken();
}
