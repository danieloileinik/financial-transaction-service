using System;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Domain;

public interface IPinHasher
{
    string Hash(Guid accountId, PinCode pin);

    bool Verify(Guid accountId, PinCode pin, string hash);
}
