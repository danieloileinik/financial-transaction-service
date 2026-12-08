namespace FinancialTransactionService.Application.Abstractions.Security;

public interface ISystemPasswordProvider
{
    bool VerifyAdmin(string password);

    bool VerifyAtm(string password);
}
