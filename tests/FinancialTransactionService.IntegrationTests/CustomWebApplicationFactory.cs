using System.Security.Cryptography;
using FinancialTransactionService.Infrastructure.Persistence;
using FinancialTransactionService.Presentation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    internal const string AdminPassword = "IntegrationAdminCredential";
    internal const string AtmPassword = "IntegrationAtmCredential";

    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:15.1")
        .WithDatabase("testdb")
        .WithUsername("testuser")
        .WithPassword("testpass")
        .Build();

    internal string ConnectionString => _postgresContainer.GetConnectionString();
    internal string PinHashKey { get; } =
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            await _postgresContainer.DisposeAsync();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                        ["JwtSettings:SecretKey"] = Convert.ToHexString(
                            RandomNumberGenerator.GetBytes(32)
                        ),
                        ["Security:AdminPassword"] = AdminPassword,
                        ["Security:AtmPassword"] = AtmPassword,
                        ["Security:PinHashKey"] = PinHashKey,
                    }
                );
            }
        );
    }
}
