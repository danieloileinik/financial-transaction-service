using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Persistence;
using FinancialTransactionService.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Options;

namespace FinancialTransactionService.Infrastructure.Migrations;

public sealed class MigrationContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string PinHashMigration = "20261208133945_ProtectMoneyOperationsAndPin";
    private const int BatchSize = 256;

    public AppDbContext CreateDbContext(string[] args) =>
        CreateDbContext(
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection"),
            Environment.GetEnvironmentVariable("Security__PinHashKey")
        );

    public static AppDbContext CreateDbContext(string? connectionString, string? pinHashKey)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .UseSeeding((db, _) => HashLegacyPins((AppDbContext)db, pinHashKey))
            .Options;
        return new AppDbContext(options);
    }

    private static void HashLegacyPins(AppDbContext db, string? pinHashKey)
    {
        if (!db.Database.GetAppliedMigrations().Contains(PinHashMigration))
            return;

        var legacyAccounts = db
            .Accounts.IgnoreQueryFilters()
            .Where(account =>
                EF.Property<string>(account, AppDbContext.PinHashProperty).Length == 4
            )
            .OrderBy(account => account.Id)
            .Take(BatchSize);
        IPinHasher? hasher = null;
        while (true)
        {
            var batch = legacyAccounts.ToList();
            if (batch.Count == 0)
                return;

            hasher ??= CreatePinHasher(pinHashKey);
            foreach (var account in batch)
            {
                var hash = db.Entry(account).Property<string?>(AppDbContext.PinHashProperty);
                var pin = PinCode.Create(hash.CurrentValue);
                if (pin.IsError)
                    throw new InvalidOperationException(
                        $"Invalid legacy PIN for account {account.Id}."
                    );

                hash.CurrentValue = hasher.Hash(account.Id, pin.Value);
            }

            db.SaveChanges();
            db.ChangeTracker.Clear();
        }
    }

    private static IPinHasher CreatePinHasher(string? key)
    {
        var settings = new SystemSecuritySettings { PinHashKey = key ?? "" };
        if (!settings.HasValidPinKey())
            throw new InvalidOperationException(
                "Security__PinHashKey must be a base64-encoded 32-byte key to upgrade legacy PINs."
            );

        return new PinHasher(Options.Create(settings));
    }
}
