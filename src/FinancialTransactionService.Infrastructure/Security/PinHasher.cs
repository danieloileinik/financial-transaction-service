using System.Security.Cryptography;
using System.Text;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace FinancialTransactionService.Infrastructure.Security;

internal sealed class PinHasher(IOptions<SystemSecuritySettings> settings) : IPinHasher
{
    private readonly byte[] _key = Convert.FromBase64String(settings.Value.PinHashKey);

    public string Hash(Guid accountId, PinCode pin) =>
        Convert.ToHexString(
            HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{accountId:N}:{pin.Value}"))
        );

    public bool Verify(Guid accountId, PinCode pin, string hash) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Hash(accountId, pin)),
            Encoding.ASCII.GetBytes(hash)
        );
}
