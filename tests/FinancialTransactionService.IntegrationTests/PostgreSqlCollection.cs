using Xunit;

namespace FinancialTransactionService.IntegrationTests;

[CollectionDefinition(nameof(PostgreSqlCollection))]
public sealed class PostgreSqlCollection : ICollectionFixture<CustomWebApplicationFactory>;
