using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionService.Infrastructure.Persistence;

internal sealed class AccountQueries(AppDbContext dbContext) : IAccountQueries
{
    public Task<BalanceResponse?> GetBalanceAsync(Guid accountId, CancellationToken ct = default)
    {
        return dbContext
            .Accounts.Where(a => a.Id == accountId)
            .ProjectBalances()
            .SingleOrDefaultAsync(ct);
    }

    public async Task<TransactionsResponse?> GetHistoryAsync(
        Guid accountId,
        TransactionRequest? range,
        CancellationToken ct = default
    )
    {
        range ??= new TransactionRequest();
        var accounts = dbContext.Accounts.Where(a => a.Id == accountId);
        var transactions = dbContext.Transactions.Where(t =>
            t.AccountId == accountId && accounts.Any()
        );
        if (range.From is { } from)
        {
            var utcFrom = from.ToUniversalTime();
            transactions = transactions.Where(t => t.Timestamp >= utcFrom);
        }

        if (range.To is { } to)
        {
            var utcTo = to.ToUniversalTime();
            transactions = transactions.Where(t => t.Timestamp <= utcTo);
        }

        if (range is { BeforeTimestamp: { } timestamp, BeforeId: { } id })
        {
            var utcTimestamp = timestamp.ToUniversalTime();
            transactions = transactions.Where(t =>
                EF.Functions.LessThan(
                    ValueTuple.Create(t.Timestamp, t.Id),
                    ValueTuple.Create(utcTimestamp, id)
                )
            );
        }

        var page = await transactions
            .OrderByDescending(t => t.Timestamp)
            .ThenByDescending(t => t.Id)
            .Take(range.Limit + 1)
            .ProjectTransactions()
            .ToListAsync(ct);
        if (page.Count == 0 && !await accounts.AnyAsync(ct))
            return null;

        if (page.Count <= range.Limit)
            return new TransactionsResponse(page);

        page.RemoveAt(range.Limit);
        var last = page[^1];
        return new TransactionsResponse(
            page,
            new TransactionsResponse.Cursor(last.Timestamp, last.Id)
        );
    }
}
