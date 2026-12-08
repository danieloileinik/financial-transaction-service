using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[Collection(nameof(PostgreSqlCollection))]
public class MigrationTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task UpgradesExistingPinsAndBalancesAndCanRerun()
    {
        var connection = new NpgsqlConnectionStringBuilder(factory.ConnectionString)
        {
            Database = $"upgrade_{Guid.NewGuid():N}",
        };
        await using var db = MigrationContextFactory.CreateDbContext(
            connection.ConnectionString,
            factory.PinHashKey
        );
        db.Database.Migrate("20260404172104_SetDefaultSchema");
        var id = Guid.NewGuid();
        var deleted = Guid.NewGuid();
        const string pin = "4210";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO public.accounts ("Id", "Balance", "IsLocked", "IsDeleted", "PinCode")
            VALUES ({id}, 6000000.50, false, false, {pin}), ({deleted}, 5, false, true, {pin})
            """
        );
        var hasher = factory.Services.GetRequiredService<IPinHasher>();

        db.Database.Migrate();
        db.Database.Migrate();
        var active = (await db.Accounts.SingleAsync(a => a.Id == id));
        var firstHash = db.Entry(active).Property<string>("_pinHash").CurrentValue;
        var removed = await db.Accounts.IgnoreQueryFilters().SingleAsync(a => a.Id == deleted);
        var removedHash = db.Entry(removed).Property<string>("_pinHash").CurrentValue;

        Assert.Equal(6_000_000.50m, active.Balance.Amount);
        Assert.True(active.VerifyPin(PinCode.Create(pin).Value, hasher));
        Assert.Equal(64, firstHash.Length);
        Assert.Equal(64, removedHash.Length);
        Assert.NotEqual(firstHash, removedHash);
    }
}
