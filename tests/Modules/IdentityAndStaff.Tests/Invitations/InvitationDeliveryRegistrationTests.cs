using IdentityAndStaff;
using IdentityAndStaff.Infrastructure.Invitations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace IdentityAndStaff.Tests.Invitations;

public sealed class InvitationDeliveryRegistrationTests
{
    [Fact]
    public void DevelopmentEnvironment_RegistersLoggingDelivery()
    {
        using var host = BuildHost("Development");
        using var scope = host.Services.CreateScope();

        Assert.IsType<LoggingInvitationDelivery>(scope.ServiceProvider.GetRequiredService<IInvitationDelivery>());
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task OtherEnvironments_DoNotRegisterDevelopmentDelivery(string environment)
    {
        using var host = BuildHost(environment);
        using var scope = host.Services.CreateScope();

        var delivery = scope.ServiceProvider.GetRequiredService<IInvitationDelivery>();

        Assert.IsType<NotConfiguredInvitationDelivery>(delivery);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            delivery.DeliverAsync("someone@example.org", new Uri("https://example.org/activate?token=x"), CancellationToken.None));
    }

    private static IHost BuildHost(string environmentName)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = environmentName,
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Sofia"] = "Host=localhost;Database=unused",
        });
        builder.Services.AddStaffPersistence("Host=localhost;Database=unused");
        builder.Services.AddStaffInvitations(builder.Configuration, builder.Environment);
        return builder.Build();
    }
}
