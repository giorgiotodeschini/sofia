using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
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
public sealed class IssueOperatorInvitationEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task HealthDirector_IssuesInvitation_ReturnsLinkAndStoresOnlyTheHash()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 800);
        var pending = await CreatePendingOperatorAsync(factory, 801);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsync($"/api/staff/operators/{pending.OperatorId.Value}/invitations", content: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var link = new Uri(body.GetProperty("activationLink").GetString()!);
        var token = System.Web.HttpUtility.ParseQueryString(link.Query)["token"]!;

        await using var check = TestDatabase.CreateContext(database.Database.GetConnectionString()!);
        var stored = await check.OperatorInvitations.SingleAsync(invitation => invitation.OperatorId == pending.OperatorId);
        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.InvalidatedAt);
        Assert.Equal(Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token))), stored.TokenHash);
        Assert.NotEqual(token, stored.TokenHash);
        Assert.Equal(TimeSpan.FromHours(48), stored.ExpiresAt - stored.IssuedAt);
    }

    [Fact]
    public async Task ReissuingInvitation_InvalidatesTheEarlierOne()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 810);
        var pending = await CreatePendingOperatorAsync(factory, 811);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        var route = $"/api/staff/operators/{pending.OperatorId.Value}/invitations";
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync(route, content: null)).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync(route, content: null)).StatusCode);

        await using var check = TestDatabase.CreateContext(database.Database.GetConnectionString()!);
        var invitations = await check.OperatorInvitations
            .Where(invitation => invitation.OperatorId == pending.OperatorId)
            .OrderBy(invitation => invitation.IssuedAt)
            .ToListAsync();
        Assert.Equal(2, invitations.Count);
        Assert.NotNull(invitations[0].InvalidatedAt);
        Assert.Null(invitations[1].InvalidatedAt);
    }

    [Fact]
    public async Task ActiveAccount_CannotReceiveInvitation_AndIsRejectedAsConflict()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 820);
        var active = await SignedInClient.CreateActiveUserAsync(factory, "active.operator@example.org", StaffRoles.Operator, 821);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsync($"/api/staff/operators/{active.Id}/invitations", content: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("operator_already_active", problem.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task UnknownOperator_IsNotFound()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 830);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsync($"/api/staff/operators/{Guid.NewGuid()}/invitations", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OperatorRole_IsForbidden()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "operator@example.org", StaffRoles.Operator, 840);
        var pending = await CreatePendingOperatorAsync(factory, 841);
        using var client = await SignedInClient.ForAsync(factory, "operator@example.org");

        var response = await client.PostAsync($"/api/staff/operators/{pending.OperatorId.Value}/invitations", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<ApplicationUser> CreatePendingOperatorAsync(
        WebApplicationFactory<Program> factory,
        int number)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = StaffTestData.PendingUser($"pending{number}@example.org", StaffTestData.FiscalCodeFor(number), StaffTestData.VatNumberFor(number));
        Assert.True((await users.CreateAsync(user)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, StaffRoles.Operator)).Succeeded);
        return user;
    }
}
