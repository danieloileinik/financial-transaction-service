using System.Net;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.UseCases.Transactions.Transfer;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[Collection(nameof(PostgreSqlCollection))]
public class MoneyOperationsTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task CompetingTransfersFromOneAccountKeepBalancesAndLedgerConsistent()
    {
        var sender = await factory.CreateTestAccountAsync(balance: 100m);
        var first = await factory.CreateTestAccountAsync();
        var second = await factory.CreateTestAccountAsync();
        using var client = factory.CreateAuthenticatedUser(sender);

        var responses = await Task.WhenAll(
            client.SendMoneyAsync(
                HttpMethod.Post,
                "/api/accounts/transfer",
                new TransferRequest(first, new(80m))
            ),
            client.SendMoneyAsync(
                HttpMethod.Post,
                "/api/accounts/transfer",
                new TransferRequest(second, new(80m))
            )
        );
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var senderBalance = (await db.Accounts.FindAsync(sender))!.Balance.Amount;
        var receiverTotal =
            (await db.Accounts.FindAsync(first))!.Balance.Amount
            + (await db.Accounts.FindAsync(second))!.Balance.Amount;
        var receipt = await db.MoneyOperations.SingleAsync(o => o.AccountId == sender);
        var postings = await db.Transactions.Where(t => t.OperationId == receipt.Id).ToListAsync();

        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.Forbidden);
        Assert.Equal(20m, senderBalance);
        Assert.Equal(80m, receiverTotal);
        Assert.Single(postings.OfType<WithdrawTransaction>());
        Assert.Single(postings.OfType<DepositTransaction>());
        Assert.All(postings, posting => Assert.Equal(receipt.Timestamp, posting.Timestamp));
    }

    [Fact]
    public async Task DuplicateTransferReturnsSameResultAndRejectsAnAlteredRequest()
    {
        var sender = await factory.CreateTestAccountAsync(balance: 50m);
        var receiver = await factory.CreateTestAccountAsync();
        var operationId = Guid.NewGuid();
        using var client = factory.CreateAuthenticatedUser(sender);
        var request = new TransferRequest(receiver, new(50m));

        var responses = await Task.WhenAll(
            client.SendMoneyAsync(HttpMethod.Post, "/api/accounts/transfer", request, operationId),
            client.SendMoneyAsync(HttpMethod.Post, "/api/accounts/transfer", request, operationId)
        );
        using var conflict = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/transfer",
            request with
            {
                Amount = new(40m),
            },
            operationId
        );
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var balance = (await db.Accounts.FindAsync(receiver))!.Balance.Amount;
        var postings = await db.Transactions.CountAsync(t => t.OperationId == operationId);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(50m, balance);
        Assert.Equal(2, postings);
    }

    [Fact]
    public async Task TransferRollsBackWhenTheReceiverCannotAcceptTheAmount()
    {
        var sender = await factory.CreateTestAccountAsync(balance: 10m);
        var receiver = await factory.CreateTestAccountAsync(balance: 9_999_999_999_999_999.99m);
        var operationId = Guid.NewGuid();
        using var client = factory.CreateAuthenticatedUser(sender);

        using var response = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/transfer",
            new TransferRequest(receiver, new(1m)),
            operationId
        );
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var balance = (await db.Accounts.FindAsync(sender))!.Balance.Amount;
        var saved = await db.MoneyOperations.AnyAsync(o => o.Id == operationId);
        var postings = await db.Transactions.CountAsync(t =>
            t.AccountId == sender || t.AccountId == receiver
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(10m, balance);
        Assert.False(saved);
        Assert.Equal(0, postings);
    }

    [Fact]
    public async Task StaleAccountUpdateRollsBackItsPosting()
    {
        var accountId = await factory.CreateTestAccountAsync(balance: 100m);
        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();
        var firstDb = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var first = (await firstDb.Accounts.FindAsync(accountId))!;
        var stale = (await secondDb.Accounts.FindAsync(accountId))!;
        var amount = Money.CreateOperationAmount(90m).Value;

        first.Withdraw(amount);
        firstDb.Transactions.Add(new WithdrawTransaction(accountId, amount, DateTimeOffset.UtcNow));
        await firstDb.SaveChangesAsync();
        stale.Withdraw(amount);
        secondDb.Transactions.Add(
            new WithdrawTransaction(accountId, amount, DateTimeOffset.UtcNow)
        );
        var failure = await Record.ExceptionAsync(() => secondDb.SaveChangesAsync());

        Assert.IsType<DbUpdateConcurrencyException>(failure);
        Assert.Equal(1, await firstDb.Transactions.CountAsync(t => t.AccountId == accountId));
    }

    [Fact]
    public async Task ConfirmedDepositPostsOnceAndLargeBalanceRoundTrips()
    {
        var accountId = await factory.CreateTestAccountAsync(balance: 5_000_000m);
        var operationId = Guid.NewGuid();
        using var client = factory.CreateAuthenticatedAtm();
        var request = new AtmDepositRequest(accountId, 0.01m);

        using var first = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/deposit/atm",
            request,
            operationId
        );
        using var repeated = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/deposit/atm",
            request,
            operationId
        );
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var account = await db.Accounts.FindAsync(accountId);
        var postings = await db.Transactions.CountAsync(t => t.OperationId == operationId);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        Assert.Equal(5_000_000.01m, account!.Balance.Amount);
        Assert.Equal(1, postings);
    }
}
