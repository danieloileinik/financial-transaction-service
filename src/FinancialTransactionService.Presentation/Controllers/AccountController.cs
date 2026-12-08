using System.Security.Claims;
using FinancialTransactionService.Application.Abstractions.Security;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Application.UseCases.Accounts;
using FinancialTransactionService.Application.UseCases.Transactions;
using FinancialTransactionService.Application.UseCases.Transactions.Transfer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinancialTransactionService.Presentation.Controllers;

[Authorize(Policy = SecurityRoles.User)]
[ApiController]
[Route("/api/accounts")]
public class AccountController(
    ViewBalanceHandler balanceHandler,
    ChangeBalanceHandler changeBalanceHandler,
    ViewTransactionsHandler viewTransactionsHandler,
    TransferMoneyHandler transferMoneyHandler,
    SetPinHandler setPinHandler,
    SetPasswordHandler setPasswordHandler,
    ChangePasswordHandler changePasswordHandler,
    CreateAccountHandler createAccountHandler,
    AccountPinRateLimiter pinRateLimiter
) : ControllerBase
{
    private Guid AccountId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("balance")]
    public async Task<ActionResult<BalanceResponse>> GetBalance(CancellationToken ct)
    {
        var result = await balanceHandler.Execute(AccountId, ct);
        return result.IsError ? ErrorHandler.Handle(result) : Ok(result.Value);
    }

    [HttpGet("transactions")]
    public async Task<ActionResult<TransactionsResponse>> GetTransactions(
        [FromQuery] TransactionRequest? request = null,
        CancellationToken ct = default
    )
    {
        var result = await viewTransactionsHandler.Execute(AccountId, request, ct);
        return result.IsError ? ErrorHandler.Handle(result) : Ok(result.Value);
    }

    [HttpPut("pin")]
    [EnableRateLimiting(PresentationServices.CredentialRateLimit)]
    public async Task<ActionResult> SetPin(
        [FromBody] SetPinCodeRequest request,
        CancellationToken ct
    )
    {
        var id = AccountId;
        using var attempt = pinRateLimiter.Acquire(id);
        if (!attempt.IsAcquired)
            return StatusCode(StatusCodes.Status429TooManyRequests);

        var result = await setPinHandler.Execute(id, request, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpPut("password/set")]
    [EnableRateLimiting(PresentationServices.CredentialRateLimit)]
    public async Task<ActionResult> SetPassword(
        [FromBody] SetPasswordRequest request,
        CancellationToken ct
    )
    {
        var result = await setPasswordHandler.Execute(AccountId, request, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpPut("password/change")]
    [EnableRateLimiting(PresentationServices.CredentialRateLimit)]
    public async Task<ActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken ct
    )
    {
        var result = await changePasswordHandler.Execute(AccountId, request, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpPost("withdraw/atm")]
    public async Task<ActionResult> Withdraw(
        [FromBody] MoneyOperationRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid operationId,
        CancellationToken ct
    )
    {
        var result = await changeBalanceHandler.Withdraw(
            AccountId,
            request.Amount,
            operationId,
            ct
        );
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [HttpPost("transfer")]
    public async Task<ActionResult> Transfer(
        [FromBody] TransferRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid operationId,
        CancellationToken ct
    )
    {
        var result = await transferMoneyHandler.Execute(AccountId, request, operationId, ct);
        return result.IsError ? ErrorHandler.Handle(result) : NoContent();
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting(PresentationServices.CredentialRateLimit)]
    public async Task<ActionResult<AccountResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken ct
    )
    {
        var result = await createAccountHandler.Execute(request, ct);
        return result.IsError ? ErrorHandler.Handle(result) : Ok(result.Value);
    }
}
