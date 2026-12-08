using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.Errors;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Application.UseCases.Accounts;

public class AccessAccountHandler(
    IAccountRepository accountRepository,
    IPasswordHasher passwordHasher,
    IPinHasher pinHasher
)
{
    public async Task<ErrorOr<Success>> GetFromAtmAsync(
        UserAuthRequest.UserAtmAuthRequest request,
        CancellationToken ct = default
    )
    {
        var pin = PinCode.Create(request.Pin);
        if (pin.IsError)
            return pin.FirstError;

        var account = await accountRepository.GetByIdAsync(request.AccountId, ct);
        if (account is null || !account.VerifyPin(pin.Value, pinHasher))
            return AccountErrors.IncorrectPin;
        return Result.Success;
    }

    public async Task<ErrorOr<Success>> GetOnline(
        UserAuthRequest.UserOnlineAuthRequest request,
        CancellationToken ct = default
    )
    {
        var account = await accountRepository.GetByIdAsync(request.AccountId, ct);

        if (account == null || !account.VerifyPassword(request.Password, passwordHasher))
            return AccountErrors.IncorrectPassword;
        return Result.Success;
    }
}
