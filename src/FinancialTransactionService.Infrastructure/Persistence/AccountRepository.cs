using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionService.Infrastructure.Persistence;

public class AccountRepository(AppDbContext dbContext) : IAccountRepository
{
    public void Add(Account account)
    {
        dbContext.Accounts.Add(account);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var updated = await dbContext
            .Accounts.Where(a => a.Id == id)
            .ExecuteUpdateAsync(
                s => s.SetProperty(a => EF.Property<bool>(a, "IsDeleted"), true),
                ct
            );
        return updated == 1;
    }

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Account>> GetForTransferAsync(
        Guid sender,
        Guid receiver,
        CancellationToken ct
    ) => await dbContext.Accounts.Where(a => a.Id == sender || a.Id == receiver).ToListAsync(ct);
}
