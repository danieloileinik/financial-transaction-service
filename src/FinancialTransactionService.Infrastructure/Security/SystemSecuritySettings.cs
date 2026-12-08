namespace FinancialTransactionService.Infrastructure.Security;

internal sealed class SystemSecuritySettings
{
    public string AdminPassword { get; set; } = "";
    public string AtmPassword { get; set; } = "";
    public string PinHashKey { get; set; } = "";

    public bool HasValidPinKey() =>
        Convert.TryFromBase64String(PinHashKey, stackalloc byte[32], out var length)
        && length == 32;
}
