using ErrorOr;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionService.Presentation;

public static class ErrorHandler
{
    public static ActionResult Handle<T>(ErrorOr<T> result)
    {
        var error = result.FirstError;
        return error.Type switch
        {
            ErrorType.NotFound => new NotFoundObjectResult(error.Description),
            ErrorType.Validation => new BadRequestObjectResult(error.Description),
            ErrorType.Unauthorized => new UnauthorizedObjectResult(error.Description),
            ErrorType.Forbidden => new ObjectResult(error.Description)
            {
                StatusCode = StatusCodes.Status403Forbidden,
            },
            ErrorType.Conflict => new ConflictObjectResult(error.Description),
            _ => new StatusCodeResult(500),
        };
    }
}
