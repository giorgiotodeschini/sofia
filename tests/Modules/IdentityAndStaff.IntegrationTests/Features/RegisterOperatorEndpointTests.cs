using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Features.RegisterOperator;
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
public sealed class RegisterOperatorEndpointTests(PostgresFixture fixture)
{
    private const string Route = "/api/staff/operators";

    [Fact]
    public async Task HealthDirector_RegistersPendingOperator_WithNormalizedFiscalCode()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 900);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsJsonAsync(Route, ValidRequest(email: "new.operator@example.org", fiscalCode: "rssmra80a01f205z", vatNumber: "01234567890"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var operatorId = body.GetProperty("operatorId").GetGuid();

        await using var check = TestDatabase.CreateContext(database.Database.GetConnectionString()!);
        var created = await check.Users.SingleAsync(user => user.Id == operatorId);
        Assert.True(created.IsPendingActivation);
        Assert.Equal("RSSMRA80A01F205Z", created.FiscalCode.Value);
        Assert.Equal("new.operator@example.org", created.Email);
        Assert.Contains(StaffRoles.Operator, await RolesOfAsync(check, created));
        Assert.DoesNotContain(StaffRoles.HealthDirector, await RolesOfAsync(check, created));
    }

    [Theory]
    [InlineData("lastName")]
    [InlineData("firstName")]
    public async Task MissingOrBlankName_IsRejectedWithFieldError(string field)
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 901);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        var request = field == "lastName"
            ? ValidRequest("a@example.org", "RSSMRA80A01F205Z", "01234567890") with { LastName = null }
            : ValidRequest("a@example.org", "RSSMRA80A01F205Z", "01234567890") with { FirstName = "   " };

        var response = await client.PostAsJsonAsync(Route, request);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, field);
    }

    [Fact]
    public async Task FifteenCharacterFiscalCode_IsRejectedWithFieldError()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 902);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsJsonAsync(Route, ValidRequest("a@example.org", "RSSMRA80A01F205", "01234567890"));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "fiscalCode");
    }

    [Fact]
    public async Task NonNumericVatNumber_IsRejectedWithFieldError()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 903);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsJsonAsync(Route, ValidRequest("a@example.org", "RSSMRA80A01F205Z", "IT01234567890"));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "vatNumber");
    }

    [Fact]
    public async Task DuplicateEmail_IsRejectedAsConflict()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 904);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(Route, ValidRequest("dup@example.org", "BNCGLI70A41G224X", "11111111111"))).StatusCode);

        var response = await client.PostAsJsonAsync(Route, ValidRequest("dup@example.org", "VRDLGI70A41G224X", "22222222222"));

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "email_already_registered");
    }

    [Fact]
    public async Task DuplicateFiscalCode_IsRejectedAsConflict()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 905);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(Route, ValidRequest("one@example.org", "BNCGLI70A41G224X", "11111111111"))).StatusCode);

        var response = await client.PostAsJsonAsync(Route, ValidRequest("two@example.org", "BNCGLI70A41G224X", "22222222222"));

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "fiscal_code_already_registered");
    }

    [Fact]
    public async Task DuplicateVatNumber_IsRejectedAsConflict()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 906);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(Route, ValidRequest("one@example.org", "BNCGLI70A41G224X", "11111111111"))).StatusCode);

        var response = await client.PostAsJsonAsync(Route, ValidRequest("two@example.org", "VRDLGI70A41G224X", "11111111111"));

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "vat_number_already_registered");
    }

    [Fact]
    public async Task OperatorRole_IsForbidden()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "operator@example.org", StaffRoles.Operator, 907);
        using var client = await SignedInClient.ForAsync(factory, "operator@example.org");

        var response = await client.PostAsJsonAsync(Route, ValidRequest("a@example.org", "BNCGLI70A41G224X", "11111111111"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousCaller_IsUnauthenticated()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.PostAsJsonAsync(Route, ValidRequest("a@example.org", "BNCGLI70A41G224X", "11111111111"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RequestingHealthDirectorRole_IsRejectedWithRolesError()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 908);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        var request = ValidRequest("a@example.org", "BNCGLI70A41G224X", "11111111111") with { Roles = [StaffRoles.HealthDirector] };

        var response = await client.PostAsJsonAsync(Route, request);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "roles");
    }

    private static RegisterOperatorRequest ValidRequest(string email, string fiscalCode, string vatNumber) =>
        new("Maria", "Rossi", fiscalCode, vatNumber, email, null);

    private static async Task<List<string>> RolesOfAsync(StaffDbContext db, ApplicationUser user)
    {
        return await (from link in db.UserRoles
                      join role in db.Roles on link.RoleId equals role.Id
                      where link.UserId == user.Id
                      select role.Name!).ToListAsync();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected, string marker)
    {
        Assert.Equal(expected, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        if (expected == HttpStatusCode.BadRequest && marker is "firstName" or "lastName" or "fiscalCode" or "vatNumber" or "roles")
        {
            Assert.True(problem.TryGetProperty("errors", out var errors), "Expected field errors.");
            Assert.True(errors.TryGetProperty(marker, out _), $"Expected an error for field '{marker}'.");
        }
        else
        {
            Assert.Equal(marker, problem.GetProperty("errorCode").GetString());
        }
    }
}
