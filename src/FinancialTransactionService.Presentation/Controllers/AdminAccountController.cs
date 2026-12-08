using FinancialTransactionService.Application.Abstractions.Security;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Application.UseCases.Accounts;
using FinancialTransactionService.Application.UseCases.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionService.Presentation.Controllers;

[Authorize(Policy = SecurityRoles.Admin)]
[ApiController]
[Route("api/admin/accounts")]
public class AdminAccountController(
    DeleteAccountHandler deleteAccountHandler,
    CreateAccountHandler createAccountHandler,
    LockAccountHandler lockAccountHandler,
    ChangeBalanceHandler changeBalanceHandler,
    ViewTransactionsHandler viewTransactionsHandler
) : ControllerBase
{
    [HttpPost("")]
    public async Task<ActionResult<AccountResponse>> CreateAccount(CancellationToken ct)
    {
        var result = await createAccountHandler.Execute(ct);
        return result.IsError ? ErrorHandler.Handle(result) : Ok(result.Value);
    }

    [HttpPost("{id:guid}/lock")]
    public async Task<IActionResult> LockAccount([FromRoute] Guid id, CancellationToken ct)
    {
        var result = await lockAccountHandler.Lock(id, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpPost("{id:guid}/unlock")]
    public async Task<IActionResult> UnlockAccount(Guid id, CancellationToken ct)
    {
        var result = await lockAccountHandler.Unlock(id, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAccount(Guid id, CancellationToken ct)
    {
        var result = await deleteAccountHandler.Execute(id, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpPut("{id:guid}/balance")]
    public async Task<IActionResult> AdjustBalance(
        Guid id,
        [FromBody] MoneyOperationRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid operationId,
        CancellationToken ct
    )
    {
        var result = await changeBalanceHandler.AdjustByAdmin(id, request.Amount, operationId, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpGet("{id:guid}/transactions")]
    public async Task<ActionResult<TransactionsResponse>> GetAccountTransactions(
        Guid id,
        [FromQuery] TransactionRequest? request = null,
        CancellationToken ct = default
    )
    {
        var result = await viewTransactionsHandler.Execute(id, request, ct);
        return result.IsError ? ErrorHandler.Handle(result) : Ok(result.Value);
    }
}
