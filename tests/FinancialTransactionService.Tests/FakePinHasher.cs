using System;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Tests;

internal sealed class FakePinHasher : IPinHasher
{
    public string Hash(Guid accountId, PinCode pin) => $"HASHED_{accountId}_{pin.Value}";

    public bool Verify(Guid accountId, PinCode pin, string hash) => hash == Hash(accountId, pin);
}
