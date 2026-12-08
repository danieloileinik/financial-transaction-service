using System.Globalization;
using System.Security.Cryptography;
using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Application.UseCases.Accounts;

public class CreateAccountHandler(
    IAccountRepository accountRepository,
    IPasswordHasher passwordHasher,
    IPinHasher pinHasher,
    IUnitOfWork unitOfWork
)
{
    public async Task<ErrorOr<AccountResponse>> Execute(
        RegisterRequest request,
        CancellationToken ct = default
    )
    {
        var pin = PinCode.Create(request.Pin);
        if (pin.IsError)
            return pin.FirstError;

        return await Create(pin.Value, request.Password, ct);
    }

    public Task<ErrorOr<AccountResponse>> Execute(CancellationToken ct = default)
    {
        var pin = PinCode.Create(
            RandomNumberGenerator.GetInt32(10000).ToString("D4", CultureInfo.InvariantCulture)
        );
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        return Create(pin.Value, password, ct);
    }

    private async Task<ErrorOr<AccountResponse>> Create(
        PinCode pin,
        string password,
        CancellationToken ct
    )
    {
        var account = new Account();
        account.SetPin(pin, pinHasher);
        account.SetPassword(password, passwordHasher);
        accountRepository.Add(account);

        var saved = await unitOfWork.SaveChangesAsync(ct);
        return saved.IsError ? saved.FirstError : new AccountResponse(account.Id);
    }
}
