using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Infrastructure.Persistence;
using IdentityAndStaff.IntegrationTests.Hosting;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Features;

[Collection(PostgresCollection.Name)]
public sealed class SignInOperatorEndpointTests(PostgresFixture fixture)
{
    private const string Route = "/api/staff/sessions";

    [Fact]
    public async Task ActiveOperator_WithCorrectPassword_GetsSessionCookie()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "active@example.org", StaffRoles.Operator, 500);
        using var anonymous = AnonymousClient(factory);

        var response = await anonymous.PostAsJsonAsync(Route, new { email = "active@example.org", password = SignedInClient.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("requiresTwoFactor").GetBoolean());
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task WrongPassword_IsRejectedWithGenericError_AndNoCookie()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "active@example.org", StaffRoles.Operator, 501);
        using var anonymous = AnonymousClient(factory);

        var response = await anonymous.PostAsJsonAsync(Route, new { email = "active@example.org", password = "Wrong-Password-99!" });

        await AssertInvalidCredentialsAsync(response);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task UnknownEmail_IsRejectedWithTheSameGenericError()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using var anonymous = AnonymousClient(factory);

        var response = await anonymous.PostAsJsonAsync(Route, new { email = "nobody@example.org", password = SignedInClient.Password });

        await AssertInvalidCredentialsAsync(response);
    }

    [Fact]
    public async Task PendingAccount_CannotSignIn_EvenWithCorrectPassword()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var pending = StaffTestData.PendingUser("pending@example.org", StaffTestData.FiscalCodeFor(510), StaffTestData.VatNumberFor(510));
            Assert.True((await users.CreateAsync(pending, SignedInClient.Password)).Succeeded);
        }
        using var anonymous = AnonymousClient(factory);

        var response = await anonymous.PostAsJsonAsync(Route, new { email = "pending@example.org", password = SignedInClient.Password });

        await AssertInvalidCredentialsAsync(response);
    }

    [Fact]
    public async Task FiveConsecutiveFailures_LockTheAccount_EvenForTheCorrectPassword()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "locked@example.org", StaffRoles.Operator, 520);
        using var anonymous = AnonymousClient(factory);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await AssertInvalidCredentialsAsync(await anonymous.PostAsJsonAsync(Route, new { email = "locked@example.org", password = "Wrong-Password-99!" }));
        }

        var afterLockout = await anonymous.PostAsJsonAsync(Route, new { email = "locked@example.org", password = SignedInClient.Password });

        await AssertInvalidCredentialsAsync(afterLockout);
        Assert.False(afterLockout.Headers.Contains("Set-Cookie"));
    }

    private static HttpClient AnonymousClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task AssertInvalidCredentialsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invalid_credentials", body.GetProperty("errorCode").GetString());
    }
}
