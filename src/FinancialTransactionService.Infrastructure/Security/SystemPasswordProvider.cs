using System.Security.Cryptography;
using System.Text;
using FinancialTransactionService.Application.Abstractions.Security;
using Microsoft.Extensions.Options;

namespace FinancialTransactionService.Infrastructure.Security;

internal sealed class SystemPasswordProvider(IOptions<SystemSecuritySettings> settings)
    : ISystemPasswordProvider
{
    private readonly byte[] _admin = Digest(settings.Value.AdminPassword);
    private readonly byte[] _atm = Digest(settings.Value.AtmPassword);

    public bool VerifyAdmin(string password) =>
        CryptographicOperations.FixedTimeEquals(_admin, Digest(password));

    public bool VerifyAtm(string password) =>
        CryptographicOperations.FixedTimeEquals(_atm, Digest(password));

    private static byte[] Digest(string password) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(password));
}
