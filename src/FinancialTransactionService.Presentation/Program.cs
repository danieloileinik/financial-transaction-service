using FinancialTransactionService.Application.Extensions;
using FinancialTransactionService.Infrastructure;

namespace FinancialTransactionService.Presentation;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddApplication().AddInfrastructure(builder.Configuration).AddPresentation(builder.Configuration);

        await using var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/health", () => "OK");
        app.MapControllers();

        await app.RunAsync();
    }
}
