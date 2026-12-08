using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Errors;
using FinancialTransactionService.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinancialTransactionService.Infrastructure.Persistence;

internal sealed class EfMoneyOperationExecutor(AppDbContext dbContext) : IMoneyOperationExecutor
{
    private const int MaxAttempts = 5;

    public async Task<ErrorOr<Success>> ExecuteAsync(
        MoneyOperation operation,
        Func<CancellationToken, Task<ErrorOr<Success>>> apply,
        CancellationToken ct
    )
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var previous = await FindResultAsync(operation, ct);
            if (previous is not null)
                return previous.Value;

            try
            {
                var result = await apply(ct);
                if (result.IsError)
                    return await FindResultAsync(operation, ct) ?? result;

                dbContext.MoneyOperations.Add(operation);
                await dbContext.SaveChangesAsync(ct);
                return Result.Success;
            }
            catch (DbUpdateException error) when (CanRetry(error))
            {
                // Discard stale state before loading the accounts and recalculating the operation.
            }
            finally
            {
                dbContext.ChangeTracker.Clear();
            }
        }

        return await FindResultAsync(operation, ct) ?? AccountErrors.ConcurrentUpdate;
    }

    private async Task<ErrorOr<Success>?> FindResultAsync(
        MoneyOperation operation,
        CancellationToken ct
    )
    {
        var previous = await dbContext
            .MoneyOperations.AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == operation.Id, ct);
        if (previous is null)
            return null;

        return previous.Matches(operation)
            ? Result.Success
            : Error.Conflict(
                "Operation.IdempotencyConflict",
                "This Idempotency-Key belongs to a different operation"
            );
    }

    private static bool CanRetry(DbUpdateException error) =>
        error is DbUpdateConcurrencyException
        || error.InnerException
            is PostgresException
            {
                SqlState: PostgresErrorCodes.DeadlockDetected
                    or PostgresErrorCodes.SerializationFailure,
            }
        || error.InnerException
            is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: AppDbContext.MoneyOperationKey,
            };
}
