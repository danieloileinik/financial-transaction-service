using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialTransactionService.Application.Dto.Requests;
using FinancialTransactionService.Application.Dto.Responses;
using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;
using FinancialTransactionService.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[Collection(nameof(PostgreSqlCollection))]
public class SecurityAndHistoryTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task AtmCredentialsIssueATokenForConfirmations()
    {
        var account = await factory.CreateTestAccountAsync();
        using var client = factory.CreateClient();
        using var user = factory.CreateAuthenticatedUser(account);
        var request = new AtmDepositRequest(account, 10m);

        using var login = await client.PostAsJsonAsync(
            "/api/auth/atm",
            new SystemAuthRequest(CustomWebApplicationFactory.AtmPassword)
        );
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await login.Content.ReadAsStringAsync()
        );
        using var accepted = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/deposit/atm",
            request
        );
        using var refused = await user.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/deposit/atm",
            request
        );
        using var userRoute = await client.GetAsync("/api/accounts/balance");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, userRoute.StatusCode);
    }

    [Fact]
    public async Task PasswordSetupIsSingleUseAndChangingRequiresTheCurrentPassword()
    {
        var account = await factory.CreateTestAccountAsync(pin: "4210");
        using var client = factory.CreateAuthenticatedUser(account);

        using var initial = await client.PutAsJsonAsync(
            "/api/accounts/password/set",
            new SetPasswordRequest("InitialPassword")
        );
        using var second = await client.PutAsJsonAsync(
            "/api/accounts/password/set",
            new SetPasswordRequest("AnotherPassword")
        );
        using var unverified = await client.PutAsJsonAsync(
            "/api/accounts/password/change",
            new ChangePasswordRequest("WrongPassword", "Replacement")
        );
        using var changed = await client.PutAsJsonAsync(
            "/api/accounts/password/change",
            new ChangePasswordRequest("InitialPassword", "Replacement")
        );

        Assert.Equal(HttpStatusCode.NoContent, initial.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unverified.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
    }

    [Fact]
    public async Task PinRotationRequiresCurrentPinAndSharesTheAttemptLimit()
    {
        var account = await factory.CreateTestAccountAsync(pin: "4120");
        using var client = factory.CreateAuthenticatedUser(account);

        using var unverified = await client.PutAsJsonAsync(
            "/api/accounts/pin",
            new SetPinCodeRequest("9046")
        );
        using var changed = await client.PutAsJsonAsync(
            "/api/accounts/pin",
            new SetPinCodeRequest("9046", "4120")
        );
        var login = new UserAuthRequest.UserAtmAuthRequest(account, "9046");
        var statuses = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            using var response = await client.PostAsJsonAsync("/api/auth/user/atm", login);
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, unverified.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(
            [
                HttpStatusCode.OK,
                HttpStatusCode.OK,
                HttpStatusCode.OK,
                HttpStatusCode.TooManyRequests,
            ],
            statuses
        );
    }

    [Fact]
    public async Task HistoryCursorHandlesMultiplePostingsWithTheSameTimestamp()
    {
        var account = await factory.CreateTestAccountAsync();
        using var client = factory.CreateAuthenticatedUser(account);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var time = DateTimeOffset.UnixEpoch;
        var amount = Money.Create(1m).Value;
        var first = new DepositTransaction(account, amount, time);
        var second = new DepositTransaction(account, amount, time);
        var third = new DepositTransaction(account, amount, time);
        db.Transactions.AddRange(first, second, third);
        await db.SaveChangesAsync();

        var page = (
            await client.GetFromJsonAsync<TransactionsResponse>(
                "/api/accounts/transactions?limit=2"
            )
        )!;
        var cursor = page.NextCursor!;
        var timestamp = Uri.EscapeDataString(cursor.Timestamp.ToString("O"));
        var next = (
            await client.GetFromJsonAsync<TransactionsResponse>(
                $"/api/accounts/transactions?limit=2&beforeTimestamp={timestamp}&beforeId={cursor.Id}"
            )
        )!;

        Assert.Equal(2, page.Transactions.Count);
        Assert.Single(next.Transactions);
        Assert.Null(next.NextCursor);
        Assert.Equal(
            new[] { first.Id, second.Id, third.Id }.OrderDescending(),
            page.Transactions.Concat(next.Transactions).Select(t => t.Id)
        );
    }

    [Fact]
    public async Task WithdrawalRejectsPrecisionBeyondCentsAndRequiresAnOperationKey()
    {
        var account = await factory.CreateTestAccountAsync(balance: 20m);
        using var client = factory.CreateAuthenticatedUser(account);

        using var fraction = await client.SendMoneyAsync(
            HttpMethod.Post,
            "/api/accounts/withdraw/atm",
            new MoneyOperationRequest(0.001m)
        );
        using var missing = await client.PostAsJsonAsync(
            "/api/accounts/withdraw/atm",
            new MoneyOperationRequest(1m)
        );
        var balance = await client.GetFromJsonAsync<BalanceResponse>("/api/accounts/balance");

        Assert.Equal(HttpStatusCode.BadRequest, fraction.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(20m, balance!.Balance);
    }
}
