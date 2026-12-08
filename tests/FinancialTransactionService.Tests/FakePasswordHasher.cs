using FinancialTransactionService.Domain;

namespace FinancialTransactionService.Tests;

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"HASHED_{password}";

    public bool Verify(string password, string hash) => hash == Hash(password);
}
