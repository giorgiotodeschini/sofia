using System.Security.Claims;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Infrastructure.Identity;
using IdentityAndStaff.IntegrationTests.Hosting;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class IdentityPolicyTests(PostgresFixture fixture)
{
    private const string ValidPassword = "Correct-Horse-42!";

    [Fact]
    public async Task IdentityOptions_MatchTheSecurityPolicy()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        var options = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<IdentityOptions>>().Value;

        Assert.Equal(12, options.Password.RequiredLength);
        Assert.True(options.Password.RequireDigit);
        Assert.True(options.Password.RequireLowercase);
        Assert.True(options.Password.RequireUppercase);
        Assert.True(options.Password.RequireNonAlphanumeric);
        Assert.True(options.SignIn.RequireConfirmedEmail);
        Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), options.Lockout.DefaultLockoutTimeSpan);
        Assert.True(options.User.RequireUniqueEmail);
    }

    [Fact]
    public async Task CompliantPassword_IsAccepted()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);

        var result = await CreateWithPasswordAsync(factory, ValidPassword);

        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Code)));
    }

    [Fact]
    public async Task ElevenCharacterPassword_IsRejectedAsTooShort()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);

        var result = await CreateWithPasswordAsync(factory, "Aa1!aaaaaaa");

        Assert.Contains(result.Errors, error => error.Code == "PasswordTooShort");
    }

    [Fact]
    public async Task PasswordWithoutDigit_IsRejected()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);

        var result = await CreateWithPasswordAsync(factory, "Correct-Horse-Battery!");

        Assert.Contains(result.Errors, error => error.Code == "PasswordRequiresDigit");
    }

    [Fact]
    public async Task PasswordWithoutSymbol_IsRejected()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);

        var result = await CreateWithPasswordAsync(factory, "CorrectHorse42abc");

        Assert.Contains(result.Errors, error => error.Code == "PasswordRequiresNonAlphanumeric");
    }

    [Fact]
    public async Task HealthDirectorOnlyPolicy_AdmitsHealthDirector_AndRejectsOperator()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        var authorization = factory.Services.GetRequiredService<IAuthorizationService>();

        var director = Principal(StaffRoles.HealthDirector);
        var operatorPrincipal = Principal(StaffRoles.Operator);

        Assert.True((await authorization.AuthorizeAsync(director, policyName: StaffPolicies.HealthDirectorOnly)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(operatorPrincipal, policyName: StaffPolicies.HealthDirectorOnly)).Succeeded);
    }

    private static async Task<IdentityResult> CreateWithPasswordAsync(WebApplicationFactory<Program> factory, string password)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = StaffTestData.PendingUser("maria@example.org", StaffTestData.FiscalCodeFor(1), StaffTestData.VatNumberFor(1));
        return await users.CreateAsync(user, password);
    }

    private static ClaimsPrincipal Principal(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, role)], "test"));
}
