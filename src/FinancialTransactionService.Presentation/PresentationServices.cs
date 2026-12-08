using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using FinancialTransactionService.Application;
using FinancialTransactionService.Application.Abstractions.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FinancialTransactionService.Presentation;

internal static class PresentationServices
{
    internal const string CredentialRateLimit = "Credentials";

    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services
            .AddOptions<JwtSettings>()
            .BindConfiguration("JwtSettings")
            .Validate(
                settings =>
                    !string.IsNullOrWhiteSpace(settings.Issuer)
                    && !string.IsNullOrWhiteSpace(settings.Audience),
                "JwtSettings:Issuer and JwtSettings:Audience are required."
            )
            .Validate(
                settings =>
                    !string.IsNullOrWhiteSpace(settings.SecretKey)
                    && Encoding.UTF8.GetByteCount(settings.SecretKey) >= 32,
                "JwtSettings:SecretKey must contain at least 32 bytes."
            )
            .Validate(
                settings => settings.ExpirationMinutes > 0,
                "JwtSettings:ExpirationMinutes must be positive."
            )
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>(
                (options, jwtSettings) =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ClockSkew = TimeSpan.FromSeconds(30),
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                        ValidIssuer = jwtSettings.Value.Issuer,
                        ValidAudience = jwtSettings.Value.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtSettings.Value.SecretKey)
                        ),
                    };
                }
            );
        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                SecurityRoles.Admin,
                policy => policy.RequireRole(SecurityRoles.Admin)
            );
            options.AddPolicy(SecurityRoles.Atm, policy => policy.RequireRole(SecurityRoles.Atm));
            options.AddPolicy(
                SecurityRoles.User,
                policy =>
                    policy
                        .RequireRole(SecurityRoles.User)
                        .RequireAssertion(context =>
                            Guid.TryParse(
                                context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                                out var id
                            )
                            && id != Guid.Empty
                        )
            );
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(
                CredentialRateLimit,
                context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 90,
                            Window = TimeSpan.FromMinutes(1),
                        }
                    )
            );
        });

        services.AddSingleton<AccountPinRateLimiter>().AddControllers();
        return services;
    }
}
