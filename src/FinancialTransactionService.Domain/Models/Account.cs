using System;
using ErrorOr;
using FinancialTransactionService.Domain.Errors;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Domain.Models;

public class Account
{
    private PasswordHash? _password;

    private string? _pinHash;

    public Account() { }

    public Account(Money balance)
    {
        Balance = balance;
    }

    public Guid Id { get; } = Guid.NewGuid();

    public Money Balance { get; private set; }

    public bool IsLocked { get; private set; }

    public void Lock()
    {
        IsLocked = true;
    }

    public void Unlock()
    {
        IsLocked = false;
    }

    public ErrorOr<Success> SetPin(PinCode pin, IPinHasher pinHasher, PinCode? current = null)
    {
        if (_pinHash is not null && (current is null || !VerifyPin(current.Value, pinHasher)))
            return AccountErrors.IncorrectPin;

        _pinHash = pinHasher.Hash(Id, pin);
        return Result.Success;
    }

    public bool VerifyPin(PinCode pin, IPinHasher pinHasher)
    {
        return _pinHash is not null && pinHasher.Verify(Id, pin, _pinHash);
    }

    public ErrorOr<Success> SetPassword(string password, IPasswordHasher passwordHasher)
    {
        if (_password is not null)
            return AccountErrors.PasswordAlreadySet;

        _password = new PasswordHash(passwordHasher.Hash(password));
        return Result.Success;
    }

    public ErrorOr<Success> ChangePassword(
        string oldPassword,
        string newPassword,
        IPasswordHasher passwordHasher
    )
    {
        if (!VerifyPassword(oldPassword, passwordHasher))
            return AccountErrors.IncorrectPassword;

        _password = new PasswordHash(passwordHasher.Hash(newPassword));
        return Result.Success;
    }

    public bool VerifyPassword(string password, IPasswordHasher passwordHasher)
    {
        var hash = _password?.Value;
        return hash is not null && passwordHasher.Verify(password, hash);
    }

    public ErrorOr<Success> Deposit(Money money)
    {
        if (IsLocked)
            return AccountErrors.Locked;

        var balance = Balance.IncreaseAmount(money);
        if (balance.IsError)
            return balance.FirstError;

        Balance = balance.Value;

        return Result.Success;
    }

    public ErrorOr<Success> Withdraw(Money money)
    {
        if (IsLocked)
            return AccountErrors.Locked;

        var balance = Balance.DecreaseAmount(money);
        if (balance.IsError)
            return AccountErrors.InsufficientFunds;
        Balance = balance.Value;

        return Result.Success;
    }
}
