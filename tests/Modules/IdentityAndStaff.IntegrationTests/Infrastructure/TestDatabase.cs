using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.ValueObjects;
using IdentityAndStaff.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IdentityAndStaff.IntegrationTests.Infrastructure;

/// <summary>Creates isolated, freshly migrated databases so tests never share state.</summary>
public static class TestDatabase
{
    /// <summary>Opens another context on the same database, to simulate a concurrent request.</summary>
    public static StaffDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<StaffDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", StaffDbContext.SchemaName))
            .Options;

        return new StaffDbContext(options);
    }

    public static async Task<StaffDbContext> CreateMigratedContextAsync(PostgresFixture fixture)
    {
        var databaseName = "staff_" + Guid.NewGuid().ToString("N");

        await using (var connection = new NpgsqlConnection(fixture.ServerConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ServerConnectionString)
        {
            Database = databaseName,
        }.ConnectionString;

        var context = CreateContext(connectionString);
        await context.Database.MigrateAsync();
        return context;
    }
}

/// <summary>Builds domain users for raw persistence tests, with the Identity normalized fields set as UserManager would.</summary>
public static class StaffTestData
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);

    public static ApplicationUser PendingUser(string email, string fiscalCode, string vatNumber)
    {
        var user = ApplicationUser.RegisterAsPending(
            PersonName.Create("Maria", "firstName"),
            PersonName.Create("Rossi", "lastName"),
            FiscalCode.Create(fiscalCode),
            VatNumber.Create(vatNumber),
            email,
            Now);

        user.NormalizedUserName = user.UserName!.ToUpperInvariant();
        user.NormalizedEmail = user.Email!.ToUpperInvariant();
        return user;
    }

    /// <summary>A valid Codice Fiscale layout that is unique for numbers 0-999.</summary>
    public static string FiscalCodeFor(int number) => "RSSMRA00A01F" + number.ToString("D3") + "Z";

    public static string VatNumberFor(int number) => (10000000000L + number).ToString();
}
