using FinancialTransactionService.Application.Abstractions.Persistence;
using FinancialTransactionService.Application.Abstractions.Security;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Infrastructure.Persistence;
using FinancialTransactionService.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FinancialTransactionService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection serviceCollection)
    {
        serviceCollection
            .AddOptions<ConnectionStrings>()
            .BindConfiguration(nameof(ConnectionStrings))
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.DefaultConnection),
                "ConnectionStrings:DefaultConnection is required."
            )
            .ValidateOnStart();

        serviceCollection
            .AddOptions<SystemSecuritySettings>()
            .BindConfiguration("Security")
            .Validate(
                settings =>
                    settings.AdminPassword is { Length: >= 16 }
                    && !string.IsNullOrWhiteSpace(settings.AdminPassword),
                "Security:AdminPassword must contain at least 16 characters."
            )
            .Validate(
                settings =>
                    settings.AtmPassword is { Length: >= 16 }
                    && !string.IsNullOrWhiteSpace(settings.AtmPassword)
                    && settings.AtmPassword != settings.AdminPassword,
                "Security:AtmPassword must contain at least 16 characters and differ from the admin password."
            )
            .Validate(
                settings => settings.HasValidPinKey(),
                "Security:PinHashKey must be a base64-encoded 32-byte key."
            )
            .ValidateOnStart();

        serviceCollection
            .AddDbContextPool<AppDbContext>(
                (services, options) =>
                    options.UseNpgsql(
                        services
                            .GetRequiredService<IOptions<ConnectionStrings>>()
                            .Value.DefaultConnection
                    )
            )
            .AddScoped<IAccountRepository, AccountRepository>()
            .AddScoped<IAccountQueries, AccountQueries>()
            .AddScoped<ITransactionsRepository, TransactionsRepository>()
            .AddScoped<IMoneyOperationExecutor, EfMoneyOperationExecutor>()
            .AddSingleton<IPasswordHasher, PasswordHasher>()
            .AddSingleton<IPinHasher, PinHasher>()
            .AddSingleton<ISystemPasswordProvider, SystemPasswordProvider>()
            .AddSingleton<ITokenService, JwtTokenService>()
            .AddScoped<IUnitOfWork, EfUnitOfWork>();

        return serviceCollection;
    }
}
