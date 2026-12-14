using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.IntegrationTests.Hosting;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class SessionCookieTests(PostgresFixture fixture)
{
    [Fact]
    public async Task SignInResponse_SetsSessionCookieWithHttpOnlySecureAndStrictSameSite()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await CreateActiveUserAsync(factory, "session@example.org");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.PostAsync($"{StaffWebApplicationFactory.TestSignInPath}?email=session@example.org", content: null);

        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        var sessionCookie = Assert.Single(cookies, cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
        var attributes = sessionCookie.Split(';').Select(attribute => attribute.Trim()).ToList();
        Assert.Contains("httponly", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("secure", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", attributes, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnonymousRequest_ToProtectedEndpoint_ReturnsUnauthorizedNotRedirect()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(StaffWebApplicationFactory.ProtectedProbePath);

        Assert.NotEqual(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task CreateActiveUserAsync(WebApplicationFactory<Program> factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = StaffTestData.PendingUser(email, StaffTestData.FiscalCodeFor(3), StaffTestData.VatNumberFor(3));
        user.Activate();
        var result = await users.CreateAsync(user, "Correct-Horse-42!");
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Code)));
    }
}
