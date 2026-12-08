using FinancialTransactionService.Application.Abstractions.Security;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.UseCases.Accounts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinancialTransactionService.Presentation.Controllers;

[ApiController]
[Route("/api/auth")]
[EnableRateLimiting(PresentationServices.CredentialRateLimit)]
public class AuthController(
    ISystemPasswordProvider passwordProvider,
    ITokenService tokenService,
    AccessAccountHandler accessAccountHandler,
    AccountPinRateLimiter pinRateLimiter
) : ControllerBase
{
    [HttpPost("user/atm")]
    public async Task<IActionResult> GetUserJwt(
        [FromBody] UserAuthRequest.UserAtmAuthRequest request,
        CancellationToken ct
    )
    {
        using var attempt = pinRateLimiter.Acquire(request.AccountId);
        if (!attempt.IsAcquired)
            return StatusCode(StatusCodes.Status429TooManyRequests);

        var result = await accessAccountHandler.GetFromAtmAsync(request, ct);
        if (result.IsError)
            return ErrorHandler.Handle(result);

        var token = tokenService.GenerateUserToken(request.AccountId);
        return Ok(token);
    }

    [HttpPost("user/online")]
    public async Task<IActionResult> GetUserJwt(
        [FromBody] UserAuthRequest.UserOnlineAuthRequest request,
        CancellationToken ct
    )
    {
        var result = await accessAccountHandler.GetOnline(request, ct);
        if (result.IsError)
            return ErrorHandler.Handle(result);

        var token = tokenService.GenerateUserToken(request.AccountId);
        return Ok(token);
    }

    [HttpPost("admin")]
    public IActionResult GetAdminJwt([FromBody] SystemAuthRequest request)
    {
        if (!passwordProvider.VerifyAdmin(request.Password))
            return Unauthorized("Invalid admin password");

        return Ok(tokenService.GenerateAdminToken());
    }

    [HttpPost("atm")]
    public IActionResult GetAtmJwt([FromBody] SystemAuthRequest request)
    {
        if (!passwordProvider.VerifyAtm(request.Password))
            return Unauthorized("Invalid ATM password");

        return Ok(tokenService.GenerateAtmToken());
    }
}
