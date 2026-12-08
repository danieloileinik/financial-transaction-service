using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.Errors;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Application.UseCases.Accounts;

public class SetPinHandler(
    IAccountRepository accountRepository,
    IPinHasher pinHasher,
    IUnitOfWork unitOfWork
)
{
    public async Task<ErrorOr<Success>> Execute(
        Guid accountId,
        SetPinCodeRequest request,
        CancellationToken ct = default
    )
    {
        var pin = PinCode.Create(request.Pin);
        if (pin.IsError)
            return pin.FirstError;

        PinCode? current = null;
        if (request.CurrentPin is not null)
        {
            var parsed = PinCode.Create(request.CurrentPin);
            if (parsed.IsError)
                return parsed.FirstError;
            current = parsed.Value;
        }

        var account = await accountRepository.GetByIdAsync(accountId, ct);
        if (account is null)
            return AccountErrors.NotFound(accountId);

        var result = account.SetPin(pin.Value, pinHasher, current);
        return result.IsError ? result : await unitOfWork.SaveChangesAsync(ct);
    }
}
