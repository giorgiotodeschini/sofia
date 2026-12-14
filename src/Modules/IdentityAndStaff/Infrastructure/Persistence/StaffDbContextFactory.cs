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
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=sofia;Username=postgres;Password=postgres";

    public StaffDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<StaffDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", StaffDbContext.SchemaName))
            .Options;

        return new StaffDbContext(options);
    }
}
