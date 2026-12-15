using IdentityAndStaff.Infrastructure.Persistence;
using Xunit;

namespace IdentityAndStaff.Tests.Persistence;

public sealed class StaffDbContextFactoryTests
{
    private const string ConnectionStringVariable = "SOFIA_DESIGN_TIME_CONNECTION_STRING";

    [Fact]
    public void MissingDesignTimeConnectionString_ThrowsNamingTheVariable()
    {
        var previous = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        Environment.SetEnvironmentVariable(ConnectionStringVariable, null);

        try
        {
            var error = Assert.Throws<InvalidOperationException>(() => new StaffDbContextFactory().CreateDbContext([]));

            Assert.Contains(ConnectionStringVariable, error.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ConnectionStringVariable, previous);
        }
    }
}
