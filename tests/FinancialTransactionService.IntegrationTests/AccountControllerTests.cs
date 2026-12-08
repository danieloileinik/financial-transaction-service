using System.Net;
using System.Net.Http.Json;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Application.UseCases.Transactions.Transfer;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[Collection(nameof(PostgreSqlCollection))]
public class AccountControllerTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task GetBalance_AsUser_Returns200WithBalance()
    {
        // Arrange
        var accountId = await factory.CreateTestAccountAsync();
        var client = factory.CreateAuthenticatedUser(accountId);

        // Act
        var response = await client.GetAsync("/api/accounts/balance");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balance = await response.Content.ReadFromJsonAsync<BalanceResponse>();
        balance!.Balance.Should().Be(0m); // Initial balance
    }

    [Fact]
    public async Task Deposit_AsAtm_Returns204AndUpdatesBalance()
    {
        // Arrange
        var accountId = await factory.CreateTestAccountAsync();
        using var client = factory.CreateAuthenticatedAtm();
        var request = new AtmDepositRequest(accountId, 500m);

        // Act
        using var response = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/deposit/atm",
            request
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify balance
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var account = await db.Accounts.FindAsync(accountId);
        account!.Balance.Amount.Should().Be(500m);
    }

    [Fact]
    public async Task Transfer_AsUser_ValidAmount_Returns204AndUpdatesBalances()
    {
        // Arrange
        var senderId = await factory.CreateTestAccountAsync();
        var receiverId = await factory.CreateTestAccountAsync();

        // Deposit to sender first (as admin or directly)
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = await db.Accounts.FindAsync(senderId);
        sender!.Deposit(Money.Create(1000m).Value);
        await db.SaveChangesAsync();

        var client = factory.CreateAuthenticatedUser(senderId);
        var request = new TransferRequest(receiverId, new MoneyOperationRequest(300m));

        // Act
        using var response = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/transfer",
            request
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify balances
        await db.Entry(sender).ReloadAsync();
        var receiver = await db.Accounts.FindAsync(receiverId);
        sender.Balance.Amount.Should().Be(700m);
        receiver!.Balance.Amount.Should().Be(300m);
    }

    [Fact]
    public async Task Transfer_AsUser_InsufficientFunds_Returns403()
    {
        // Arrange
        var senderId = await factory.CreateTestAccountAsync();
        var receiverId = await factory.CreateTestAccountAsync();
        var client = factory.CreateAuthenticatedUser(senderId);
        var request = new TransferRequest(receiverId, new MoneyOperationRequest(500m)); // Balance 0

        // Act
        using var response = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/transfer",
            request
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden); // Assuming ErrorHandler returns 403 for Forbidden
    }

    [Fact]
    public async Task Transfer_ToNonExistentAccount_Returns404()
    {
        // Arrange
        var senderId = await factory.CreateTestAccountAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = await db.Accounts.FindAsync(senderId);
        sender!.Deposit(Money.Create(1000m).Value);
        await db.SaveChangesAsync();

        var client = factory.CreateAuthenticatedUser(senderId);
        var fakeReceiverId = Guid.NewGuid();
        var request = new TransferRequest(fakeReceiverId, new MoneyOperationRequest(200m));

        // Act
        using var response = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/transfer",
            request
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var content = await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task GetTransactions_AsUser_Returns200WithEmptyHistoryInitially()
    {
        // Arrange
        var accountId = await factory.CreateTestAccountAsync();
        var client = factory.CreateAuthenticatedUser(accountId);

        // Act
        var response = await client.GetAsync("/api/accounts/transactions");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await response.Content.ReadFromJsonAsync<TransactionsResponse>();
        history.Should().NotBeNull();
        history!.Transactions.Should().BeEmpty();
    }
}
