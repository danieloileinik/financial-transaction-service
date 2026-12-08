using FinancialTransactionService.Domain.Models;

namespace FinancialTransactionService.Application.Abstractions.Persistence;

public interface ITransactionsRepository
{
    void Add(Transaction transaction);
}
