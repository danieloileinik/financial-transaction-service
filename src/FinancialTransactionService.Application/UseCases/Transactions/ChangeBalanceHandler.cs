using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Errors;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Application.UseCases.Transactions;

public class ChangeBalanceHandler(
    IAccountRepository accounts,
    ITransactionsRepository transactions,
    IMoneyOperationExecutor executor
)
{
    public Task<ErrorOr<Success>> ConfirmDeposit(
        Guid accountId,
        decimal amount,
        Guid confirmationId,
        CancellationToken ct
    ) => Execute(accountId, amount, confirmationId, MoneyOperationType.AtmDeposit, ct);

    public Task<ErrorOr<Success>> Withdraw(
        Guid accountId,
        decimal amount,
        Guid operationId,
        CancellationToken ct
    ) => Execute(accountId, amount, operationId, MoneyOperationType.Withdrawal, ct);

    public Task<ErrorOr<Success>> AdjustByAdmin(
        Guid accountId,
        decimal amount,
        Guid operationId,
        CancellationToken ct
    ) =>
        Execute(
            accountId,
            Math.Abs(amount),
            operationId,
            amount > 0 ? MoneyOperationType.AdminDeposit : MoneyOperationType.AdminWithdrawal,
            ct
        );

    private async Task<ErrorOr<Success>> Execute(
        Guid accountId,
        decimal amount,
        Guid operationId,
        MoneyOperationType type,
        CancellationToken ct
    )
    {
        if (operationId == Guid.Empty)
            return Error.Validation(
                "Operation.IdempotencyKeyRequired",
                "Provide a non-empty Idempotency-Key UUID"
            );

        if (accountId == Guid.Empty)
            return Error.Validation("Account.InvalidId", "Provide a non-empty account ID");

        var money = Money.CreateOperationAmount(amount);
        if (money.IsError)
            return money.FirstError;

        var operation = new MoneyOperation(
            operationId,
            type,
            accountId,
            null,
            money.Value.Amount,
            DateTimeOffset.UtcNow
        );
        return await executor.ExecuteAsync(
            operation,
            token => Apply(operation, money.Value, token),
            ct
        );
    }

    private async Task<ErrorOr<Success>> Apply(
        MoneyOperation operation,
        Money amount,
        CancellationToken ct
    )
    {
        var account = await accounts.GetByIdAsync(operation.AccountId, ct);
        if (account is null)
            return AccountErrors.NotFound(operation.AccountId);

        var deposit =
            operation.Type is MoneyOperationType.AtmDeposit or MoneyOperationType.AdminDeposit;
        var result = deposit ? account.Deposit(amount) : account.Withdraw(amount);
        if (result.IsError)
            return result.FirstError;

        Transaction transaction = deposit
            ? new DepositTransaction(account.Id, amount, operation.Timestamp, operation.Id)
            : new WithdrawTransaction(account.Id, amount, operation.Timestamp, operation.Id);
        transactions.Add(transaction);
        return Result.Success;
    }
}
