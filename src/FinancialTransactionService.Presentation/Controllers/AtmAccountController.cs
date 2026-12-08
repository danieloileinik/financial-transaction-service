using FinancialTransactionService.Application.Abstractions.Security;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.UseCases.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionService.Presentation.Controllers;

[Authorize(Policy = SecurityRoles.Atm)]
[ApiController]
[Route("/api/accounts")]
public class AtmAccountController(ChangeBalanceHandler changeBalanceHandler) : ControllerBase
{
    [HttpPost("deposit/atm")]
    public async Task<ActionResult> Deposit(
        [FromBody] AtmDepositRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid confirmationId,
        CancellationToken ct
    )
    {
        var result = await changeBalanceHandler.ConfirmDeposit(
            request.AccountId,
            request.Amount,
            confirmationId,
            ct
        );
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }
}
