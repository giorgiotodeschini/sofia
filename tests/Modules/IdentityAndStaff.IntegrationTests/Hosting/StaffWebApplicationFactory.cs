using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Infrastructure.Invitations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace IdentityAndStaff.IntegrationTests.Hosting;

/// <summary>
/// Runs the real Sofia.Api pipeline against a dedicated test database, with optional extra configuration
/// (for example the bootstrap seed). Adds two test-only routes that exercise Identity's cookie scheme.
/// </summary>
public sealed class StaffWebApplicationFactory(string connectionString, IReadOnlyDictionary<string, string?>? extraConfiguration = null)
    : WebApplicationFactory<Program>
{
    /// <summary>Test-only route that signs an existing user in through Identity's cookie scheme.</summary>
    internal const string TestSignInPath = "/__test/sign-in";

    /// <summary>Test-only route that requires an authenticated session and otherwise challenges the default scheme.</summary>
    internal const string ProtectedProbePath = "/__test/protected";

    /// <summary>Every invitation link the host delivers during this test.</summary>
    public InvitationDeliveryRecorder Deliveries { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Sofia"] = connectionString,
            };

            foreach (var (key, value) in extraConfiguration ?? new Dictionary<string, string?>())
            {
                settings[key] = value;
            }

            configuration.AddInMemoryCollection(settings);
        });
        builder.ConfigureServices(services =>
        {
            services.AddTransient<IStartupFilter, TestRoutesStartupFilter>();

            // Registered after the module, so this replaces the Development logging delivery.
            services.AddSingleton<IInvitationDelivery>(Deliveries);
        });
    }

    private sealed class TestRoutesStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => application =>
        {
            application.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Path == TestSignInPath && HttpMethods.IsPost(context.Request.Method))
                {
                    var users = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                    var signIn = context.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
                    var user = await users.FindByEmailAsync(context.Request.Query["email"].ToString())
                        ?? throw new InvalidOperationException("Test user not found.");

                    await signIn.SignInAsync(user, isPersistent: false);
                    context.Response.StatusCode = StatusCodes.Status204NoContent;
                    return;
                }

                if (context.Request.Path == ProtectedProbePath)
                {
                    var authentication = await context.AuthenticateAsync();
                    if (!authentication.Succeeded)
                    {
                        await context.ChallengeAsync();
                        return;
                    }

                    context.Response.StatusCode = StatusCodes.Status204NoContent;
                    return;
                }

                await nextMiddleware(context);
            });

            next(application);
        };
    }
}
