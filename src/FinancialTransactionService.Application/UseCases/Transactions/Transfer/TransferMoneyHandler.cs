using ErrorOr;
using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Domain.Errors;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;

namespace FinancialTransactionService.Application.UseCases.Transactions.Transfer;

public class TransferMoneyHandler(
    IAccountRepository accountRepository,
    ITransactionsRepository transactionsRepository,
    IMoneyOperationExecutor executor
)
{
    public async Task<ErrorOr<Success>> Execute(
        Guid sender,
        TransferRequest request,
        Guid operationId,
        CancellationToken ct = default
    )
    {
        if (operationId == Guid.Empty)
            return Error.Validation(
                "Operation.IdempotencyKeyRequired",
                "Provide a non-empty Idempotency-Key UUID"
            );

        var receiver = request.ReceiverId;
        if (receiver == Guid.Empty || sender == receiver)
            return Error.Validation(
                "Transfer.InvalidReceiver",
                "Specify a different, non-empty receiver account ID"
            );

        var money = Money.CreateOperationAmount(request.Amount.Amount);
        if (money.IsError)
            return money.FirstError;

        var operation = new MoneyOperation(
            operationId,
            MoneyOperationType.Transfer,
            sender,
            receiver,
            money.Value.Amount,
            DateTimeOffset.UtcNow
        );

        return await executor.ExecuteAsync(
            operation,
            token => Apply(operation, receiver, money.Value, token),
            ct
        );
    }

    private async Task<ErrorOr<Success>> Apply(
        MoneyOperation operation,
        Guid receiver,
        Money amount,
        CancellationToken ct
    )
    {
        var accounts = await accountRepository.GetForTransferAsync(
            operation.AccountId,
            receiver,
            ct
        );
        var senderAccount = accounts.FirstOrDefault(a => a.Id == operation.AccountId);
        if (senderAccount is null)
            return AccountErrors.NotFound(operation.AccountId);

        var receiverAccount = accounts.FirstOrDefault(a => a.Id == receiver);
        if (receiverAccount is null)
            return AccountErrors.NotFound(receiver);

        var result = senderAccount.Withdraw(amount);
        if (result.IsError)
            return result.FirstError;

        result = receiverAccount.Deposit(amount);
        if (result.IsError)
            return result.FirstError;

        transactionsRepository.Add(
            new WithdrawTransaction(senderAccount.Id, amount, operation.Timestamp, operation.Id)
        );
        transactionsRepository.Add(
            new DepositTransaction(receiver, amount, operation.Timestamp, operation.Id)
        );
        return Result.Success;
    }
}
