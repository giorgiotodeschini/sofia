using IdentityAndStaff;
using IdentityAndStaff.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace IdentityAndStaff.Tests.Persistence;

public sealed class StaffConnectionStringStartupTests
{
    [Fact]
    public async Task MissingConnectionString_FailsStartupNamingTheSetting()
    {
        // A null in-memory value overrides any ConnectionStrings__Sofia variable set on the developer machine.
        using var host = BuildHost(connectionString: null);

        var error = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("ConnectionStrings:Sofia", error.Message);
    }

    [Fact]
    public async Task BlankConnectionString_FailsStartup()
    {
        using var host = BuildHost(connectionString: "   ");

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public async Task ConfiguredConnectionString_StartsWithoutConnectingToTheDatabase()
    {
        using var host = BuildHost(connectionString: "Host=localhost;Database=unused");

        await host.StartAsync();

        var options = host.Services.GetRequiredService<IOptions<StaffConnectionStringOptions>>().Value;
        Assert.Equal("Host=localhost;Database=unused", options.Sofia);
        await host.StopAsync();
    }

    private static IHost BuildHost(string? connectionString)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Development" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Sofia"] = connectionString,
        });
        builder.Services.AddStaffPersistence(builder.Configuration);
        return builder.Build();
    }
}
