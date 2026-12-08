using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[Collection(nameof(PostgreSqlCollection))]
public class AccountQueriesTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task ProjectsBalanceAndBothTransactionTypesForTheRequestedAccount()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var queries = scope.ServiceProvider.GetRequiredService<IAccountQueries>();
        var deposited = Money.Create(20.50m).Value;
        var withdrawn = Money.Create(3.25m).Value;
        var account = new Account(Money.Create(17.25m).Value);
        var other = new Account(deposited);
        var first = DateTimeOffset.UnixEpoch;
        var last = first.AddDays(1);
        var deposit = new DepositTransaction(account.Id, deposited, first);
        var withdrawal = new WithdrawTransaction(account.Id, withdrawn, last);
        db.Accounts.AddRange(account, other);
        db.Transactions.AddRange(
            deposit,
            withdrawal,
            new DepositTransaction(other.Id, deposited, first)
        );
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var balance = await queries.GetBalanceAsync(account.Id);
        var history = (await queries.GetHistoryAsync(account.Id, null))!.Transactions;
        var offset = last.ToOffset(TimeSpan.FromHours(3));
        var filtered = await queries.GetHistoryAsync(
            account.Id,
            new TransactionRequest(offset, offset)
        );

        Assert.Equal(17.25m, balance!.Balance);
        var debit = new TransactionsResponse.TransactionResponse(
            "Withdraw",
            3.25m,
            last,
            withdrawal.Id,
            null
        );
        var credit = new TransactionsResponse.TransactionResponse(
            "Deposit",
            20.50m,
            first,
            deposit.Id,
            null
        );
        Assert.Equal([debit, credit], history);
        Assert.Equal(debit, Assert.Single(filtered!.Transactions));
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task SoftDeletedAccountIsAbsentFromBothQueries()
    {
        var id = await factory.CreateTestAccountAsync();
        using var scope = factory.Services.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        var queries = scope.ServiceProvider.GetRequiredService<IAccountQueries>();

        var deleted = await accounts.DeleteAsync(id);
        var deletedAgain = await accounts.DeleteAsync(id);
        var balance = await queries.GetBalanceAsync(id);
        var history = await queries.GetHistoryAsync(id, null);

        Assert.True(deleted);
        Assert.False(deletedAgain);
        Assert.Null(balance);
        Assert.Null(history);
    }
}
