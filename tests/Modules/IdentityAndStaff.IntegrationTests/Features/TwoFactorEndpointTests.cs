using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.IntegrationTests.Hosting;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using IdentityAndStaff.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Features;

[Collection(PostgresCollection.Name)]
public sealed class TwoFactorEndpointTests(PostgresFixture fixture)
{
    private const string SetupRoute = "/api/staff/account/two-factor/setup";
    private const string EnableRoute = "/api/staff/account/two-factor";
    private const string SignInRoute = "/api/staff/sessions";
    private const string SecondFactorRoute = "/api/staff/sessions/two-factor";

    [Fact]
    public async Task ValidAuthenticatorCode_EnablesTwoFactorForTheCaller()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var operatorUser = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 530);
        using var client = await SignedInClient.ForAsync(factory, "member@example.org");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(SetupRoute, content: null)).StatusCode);

        var code = await CurrentCodeAsync(factory, operatorUser.Id);
        var response = await client.PostAsJsonAsync(EnableRoute, new { code });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var check = TestDatabase.CreateContext(connectionString);
        Assert.True((await check.Users.SingleAsync(user => user.Id == operatorUser.Id)).TwoFactorEnabled);
    }

    [Fact]
    public async Task InvalidAuthenticatorCode_IsRejected_AndNothingChanges()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var operatorUser = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 531);
        using var client = await SignedInClient.ForAsync(factory, "member@example.org");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(SetupRoute, content: null)).StatusCode);

        var response = await client.PostAsJsonAsync(EnableRoute, new { code = "000000" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var check = TestDatabase.CreateContext(connectionString);
        Assert.False((await check.Users.SingleAsync(user => user.Id == operatorUser.Id)).TwoFactorEnabled);
    }

    [Fact]
    public async Task TwoFactorEnabled_SignInWithPasswordAloneIssuesNoSession_AndSecondFactorCompletesIt()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        var operatorUser = await SignedInClient.CreateActiveUserAsync(factory, "secure@example.org", StaffRoles.Operator, 532);
        await EnableTwoFactorDirectlyAsync(factory, operatorUser.Id);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var firstFactor = await anonymous.PostAsJsonAsync(SignInRoute, new { email = "secure@example.org", password = SignedInClient.Password });

        Assert.Equal(HttpStatusCode.OK, firstFactor.StatusCode);
        Assert.True((await firstFactor.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requiresTwoFactor").GetBoolean());
        Assert.DoesNotContain(firstFactor.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
        var twoFactorCookie = CookieHeader(firstFactor, "Identity.TwoFactorUserId");

        using var request = new HttpRequestMessage(HttpMethod.Post, SecondFactorRoute)
        {
            Content = JsonContent.Create(new { code = await CurrentCodeAsync(factory, operatorUser.Id) }),
        };
        request.Headers.Add("Cookie", twoFactorCookie);
        var secondFactor = await anonymous.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, secondFactor.StatusCode);
        Assert.Contains(secondFactor.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TwoFactorEnabled_WrongSecondFactor_IssuesNoSession()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        var operatorUser = await SignedInClient.CreateActiveUserAsync(factory, "secure@example.org", StaffRoles.Operator, 533);
        await EnableTwoFactorDirectlyAsync(factory, operatorUser.Id);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var firstFactor = await anonymous.PostAsJsonAsync(SignInRoute, new { email = "secure@example.org", password = SignedInClient.Password });
        using var request = new HttpRequestMessage(HttpMethod.Post, SecondFactorRoute)
        {
            Content = JsonContent.Create(new { code = "000000" }),
        };
        request.Headers.Add("Cookie", CookieHeader(firstFactor, "Identity.TwoFactorUserId"));

        var response = await anonymous.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task AccountWithoutTwoFactor_SignsInWithPasswordAlone()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "plain@example.org", StaffRoles.Operator, 534);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await anonymous.PostAsJsonAsync(SignInRoute, new { email = "plain@example.org", password = SignedInClient.Password });

        Assert.False((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requiresTwoFactor").GetBoolean());
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TwoFactorSetup_RequiresAuthentication()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await anonymous.PostAsync(SetupRoute, content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string> CurrentCodeAsync(WebApplicationFactory<Program> factory, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(userId.ToString());
        return await AuthenticatorApp.CurrentCodeAsync(users, user!);
    }

    private static async Task EnableTwoFactorDirectlyAsync(WebApplicationFactory<Program> factory, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(userId.ToString());
        await users.ResetAuthenticatorKeyAsync(user!);
        Assert.True((await users.SetTwoFactorEnabledAsync(user!, true)).Succeeded);
    }

    private static string CookieHeader(HttpResponseMessage response, string cookieName)
    {
        var cookie = response.Headers.GetValues("Set-Cookie")
            .Select(value => value.Split(';')[0])
            .Single(value => value.StartsWith(cookieName + "=", StringComparison.Ordinal));
        return cookie;
    }
}
