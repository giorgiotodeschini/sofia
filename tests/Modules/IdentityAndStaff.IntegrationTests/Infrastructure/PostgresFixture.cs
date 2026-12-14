using Testcontainers.PostgreSql;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Infrastructure;

/// <summary>Starts one PostgreSQL 18 container shared by all integration test classes.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();

    /// <summary>Connection string to the server's default database; tests create their own databases.</summary>
    public string ServerConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync() => await _container.StartAsync();

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
