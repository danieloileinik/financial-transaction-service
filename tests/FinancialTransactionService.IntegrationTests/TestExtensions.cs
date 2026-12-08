using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialTransactionService.Application.Abstractions.Security;
using FinancialTransactionService.Domain;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionService.IntegrationTests;

public static class TestExtensions
{
    extension(CustomWebApplicationFactory factory)
    {
        public HttpClient CreateAuthenticatedUser(Guid accountId)
        {
            var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();

            var token = tokenService.GenerateUserToken(accountId);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token
            );
            return client;
        }

        public HttpClient CreateAuthenticatedAdmin()
        {
            var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();

            var token = tokenService.GenerateAdminToken();

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token
            );
            return client;
        }

        public HttpClient CreateAuthenticatedAtm()
        {
            var client = factory.CreateClient();
            var token = factory.Services.GetRequiredService<ITokenService>().GenerateAtmToken();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token
            );
            return client;
        }

        public async Task<Guid> CreateTestAccountAsync(
            string? pin = null,
            string? password = null,
            decimal balance = 0
        )
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var account = new Account(Money.Create(balance).Value);
            if (pin != null)
            {
                var pinCode = PinCode.Create(pin).Value;
                account.SetPin(pinCode, scope.ServiceProvider.GetRequiredService<IPinHasher>());
            }

            if (password != null)
                account.SetPassword(password, passwordHasher);

            db.Accounts.Add(account);
            await db.SaveChangesAsync();

            return account.Id;
        }
    }

    extension(HttpClient client)
    {
        public async Task<HttpResponseMessage> SendMoneyAsync<T>(
            HttpMethod method,
            string url,
            T body,
            Guid? operationId = null
        )
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(body),
            };
            request.Headers.Add("Idempotency-Key", (operationId ?? Guid.NewGuid()).ToString());
            return await client.SendAsync(request);
        }
    }
}
