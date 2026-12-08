using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;

namespace FinancialTransactionService.Infrastructure.Persistence;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class AccountQueryMapper
{
    public static partial IQueryable<BalanceResponse> ProjectBalances(
        this IQueryable<Account> accounts
    );

    public static partial IQueryable<TransactionsResponse.TransactionResponse> ProjectTransactions(
        this IQueryable<Transaction> transactions
    );

    [MapPropertyFromSource(
        nameof(TransactionsResponse.TransactionResponse.Type),
        Use = nameof(TransactionType)
    )]
    private static partial TransactionsResponse.TransactionResponse ToTransaction(
        Transaction transaction
    );

    private static string TransactionType(Transaction transaction) =>
        EF.Property<string>(transaction, AppDbContext.TransactionDiscriminator);

    private static decimal ToDecimal(Money money) => money.Amount;
}
