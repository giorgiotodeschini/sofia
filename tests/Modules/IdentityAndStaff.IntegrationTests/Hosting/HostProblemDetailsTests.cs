using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Hosting;

/// <summary>One host-level check per error category: status, RFC 9457 content type, and stable error code.</summary>
[Collection(PostgresCollection.Name)]
public sealed class HostProblemDetailsTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Validation_Returns400ProblemDetails()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 800);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsJsonAsync("/api/staff/services", new { name = "   " });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_failed");
    }

    [Fact]
    public async Task Unauthenticated_Returns401WithoutProblemBody()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await anonymous.PostAsJsonAsync("/api/staff/services", new { name = "Padova" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Forbidden_Returns403()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 801);
        using var member = await SignedInClient.ForAsync(factory, "member@example.org");

        var response = await member.PostAsJsonAsync("/api/staff/services", new { name = "Padova" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task NotFound_Returns404ProblemDetails()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 802);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsync($"/api/staff/operators/{Guid.NewGuid()}/invitations", content: null);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "operator_not_found");
    }

    [Fact]
    public async Task Conflict_Returns409ProblemDetails()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 803);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/staff/services", new { name = "Padova Suem 2" })).StatusCode);

        var response = await client.PostAsJsonAsync("/api/staff/services", new { name = "padova suem 2" });

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "service_name_already_exists");
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string errorCode)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.Equal(errorCode, problem.GetProperty("errorCode").GetString());
    }
}
