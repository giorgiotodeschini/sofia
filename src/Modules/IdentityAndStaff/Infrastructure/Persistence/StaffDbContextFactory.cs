using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IdentityAndStaff.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used only by the EF Core tools (<c>dotnet ef</c>) to create migrations.
/// The runtime host builds the context from configuration instead.
/// </summary>
internal sealed class StaffDbContextFactory : IDesignTimeDbContextFactory<StaffDbContext>
{
    private const string ConnectionStringVariable = "SOFIA_DESIGN_TIME_CONNECTION_STRING";

    public StaffDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable)
            ?? throw new InvalidOperationException(
                $"Set the {ConnectionStringVariable} environment variable to the design-time connection string before running EF Core tools.");

        var options = new DbContextOptionsBuilder<StaffDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", StaffDbContext.SchemaName))
            .Options;

        return new StaffDbContext(options);
    }
}
