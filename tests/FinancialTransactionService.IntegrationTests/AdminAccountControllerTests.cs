using System.Net;
using System.Net.Http.Json;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[Collection(nameof(PostgreSqlCollection))]
public class AdminAccountControllerTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task CreateAccount_AsAdmin_Returns200WithAccountId()
    {
        // Arrange
        var client = factory.CreateAuthenticatedAdmin();

        // Act
        var response = await client.PostAsync("/api/admin/accounts", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var accountResponse = await response.Content.ReadFromJsonAsync<AccountResponse>();
        accountResponse.Should().NotBeNull();
        accountResponse.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task LockAccount_AsAdmin_Returns204()
    {
        // Arrange
        var accountId = await factory.CreateTestAccountAsync();
        var client = factory.CreateAuthenticatedAdmin();

        // Act
        var response = await client.PostAsync($"/api/admin/accounts/{accountId}/lock", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify in DB
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var account = await db.Accounts.FindAsync(accountId);
        account!.IsLocked.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAccount_AsAdmin_Returns204()
    {
        // Arrange
        var accountId = await factory.CreateTestAccountAsync();
        var client = factory.CreateAuthenticatedAdmin();

        // Act
        var response = await client.DeleteAsync($"/api/admin/accounts/{accountId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify in DB
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var account = await db.Accounts.FindAsync(accountId);
        account.Should().BeNull();
    }

    [Fact]
    public async Task AdjustBalance_PositiveAmount_DepositsAndReturns204()
    {
        // Arrange
        var accountId = await factory.CreateTestAccountAsync();
        var client = factory.CreateAuthenticatedAdmin();
        var request = new MoneyOperationRequest(1000m);

        // Act
        using var response = await client.SendMoneyAsync(
            HttpMethod.Put,
            $"/api/admin/accounts/{accountId}/balance",
            request
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify balance
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var account = await db.Accounts.FindAsync(accountId);
        account!.Balance.Amount.Should().Be(1000m);
    }
}
