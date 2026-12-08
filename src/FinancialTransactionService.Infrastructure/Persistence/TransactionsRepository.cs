using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Models;

namespace FinancialTransactionService.Infrastructure.Persistence;

public class TransactionsRepository(AppDbContext dbContext) : ITransactionsRepository
{
    public void Add(Transaction transaction)
    {
        dbContext.Transactions.Add(transaction);
    }
}
