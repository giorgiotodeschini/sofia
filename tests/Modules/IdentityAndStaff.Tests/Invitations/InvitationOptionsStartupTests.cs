using IdentityAndStaff;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace IdentityAndStaff.Tests.Invitations;

public sealed class InvitationOptionsStartupTests
{
    [Fact]
    public async Task LifetimeAboveFortyEightHours_FailsStartupNamingTheSetting()
    {
        // 3.00:00:00 is 72 hours. ("72:00:00" would be read as 72 days, so it is not used here.)
        using var host = BuildHost("Invitations:Lifetime", "3.00:00:00");

        var error = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("Invitations:Lifetime", error.Message);
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    public async Task NonPositiveLifetime_FailsStartup(string lifetime)
    {
        using var host = BuildHost("Invitations:Lifetime", lifetime);

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public async Task LifetimeOfExactlyFortyEightHours_StartsSuccessfully()
    {
        using var host = BuildHost("Invitations:Lifetime", "2.00:00:00");

        await host.StartAsync();

        var options = host.Services.GetRequiredService<IOptions<Infrastructure.Configuration.InvitationOptions>>().Value;
        Assert.Equal(TimeSpan.FromHours(48), options.Lifetime);
        await host.StopAsync();
    }

    [Fact]
    public async Task DefaultLifetime_IsFortyEightHours()
    {
        using var host = BuildHost(null, null);

        await host.StartAsync();

        var options = host.Services.GetRequiredService<IOptions<Infrastructure.Configuration.InvitationOptions>>().Value;
        Assert.Equal(TimeSpan.FromHours(48), options.Lifetime);
        await host.StopAsync();
    }

    private static IHost BuildHost(string? key, string? value)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Development" });
        if (key is not null)
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { [key] = value });
        }

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Sofia"] = "Host=localhost;Database=unused",
        });
        builder.Services.AddStaffPersistence("Host=localhost;Database=unused");
        builder.Services.AddStaffInvitations(builder.Configuration, builder.Environment);
        return builder.Build();
    }
}
