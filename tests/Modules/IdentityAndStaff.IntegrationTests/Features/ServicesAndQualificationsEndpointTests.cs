using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Infrastructure.Persistence;
using IdentityAndStaff.IntegrationTests.Hosting;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Features;

[Collection(PostgresCollection.Name)]
public sealed class ServicesAndQualificationsEndpointTests(PostgresFixture fixture)
{
    private const string ServicesRoute = "/api/staff/services";
    private const string QualificationsRoute = "/api/staff/qualifications";

    [Fact]
    public async Task HealthDirector_RegistersService()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 700);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.PostAsJsonAsync(ServicesRoute, new { name = "Padova Suem 1" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var serviceId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("serviceId").GetGuid();
        await using var check = TestDatabase.CreateContext(database.Database.GetConnectionString()!);
        Assert.Equal("Padova Suem 1", (await check.Services.SingleAsync(service => service.Id == new ServiceId(serviceId))).Name);
    }

    [Fact]
    public async Task DuplicateServiceName_IgnoringCase_IsConflict()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 701);
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(ServicesRoute, new { name = "Padova Suem 1" })).StatusCode);

        var response = await client.PostAsJsonAsync(ServicesRoute, new { name = "PADOVA SUEM 1" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("service_name_already_exists", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task GrantQualification_RecordsGranterAndTime()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var director = await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 702);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 703);
        var serviceId = await RegisterServiceAsync(factory, "Vigonza Suem");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        var before = DateTimeOffset.UtcNow;

        var response = await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await using var check = TestDatabase.CreateContext(connectionString);
        var qualification = await check.OperatorServiceQualifications.SingleAsync(q => q.OperatorId == new OperatorId(member.Id));
        Assert.True(qualification.IsActive);
        Assert.Equal(new OperatorId(director.Id), qualification.GrantedBy);
        Assert.True(qualification.GrantedAt >= before.AddSeconds(-1));
    }

    [Fact]
    public async Task DuplicateActiveQualification_IsConflict()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 704);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 705);
        var serviceId = await RegisterServiceAsync(factory, "Piazzola Suem");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId })).StatusCode);

        var response = await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UnknownOperatorOrService_IsNotFound_AndNothingIsRecorded()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 706);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 707);
        var serviceId = await RegisterServiceAsync(factory, "Albignasego Suem");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var unknownOperator = await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = Guid.NewGuid(), serviceId });
        var unknownService = await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, unknownOperator.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownService.StatusCode);
        await using var check = TestDatabase.CreateContext(connectionString);
        Assert.Equal(0, await check.OperatorServiceQualifications.CountAsync());
    }

    [Fact]
    public async Task RevokeQualification_DeactivatesAndRecordsRevoker()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var director = await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 708);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 709);
        var serviceId = await RegisterServiceAsync(factory, "Piove di Sacco Automedica");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId })).StatusCode);

        var response = await client.DeleteAsync($"{QualificationsRoute}/{member.Id}/{serviceId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var check = TestDatabase.CreateContext(connectionString);
        var qualification = await check.OperatorServiceQualifications.SingleAsync(q => q.OperatorId == new OperatorId(member.Id));
        Assert.False(qualification.IsActive);
        Assert.Equal(new OperatorId(director.Id), qualification.RevokedBy);
        Assert.NotNull(qualification.RevokedAt);
    }

    [Fact]
    public async Task RevokingMissingQualification_IsNotFound()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 710);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 711);
        var serviceId = await RegisterServiceAsync(factory, "Vigonza Attrezzata");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");

        var response = await client.DeleteAsync($"{QualificationsRoute}/{member.Id}/{serviceId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RevokedPair_CanBeGrantedAgain()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 712);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 713);
        var serviceId = await RegisterServiceAsync(factory, "Padova Attrezzata");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{QualificationsRoute}/{member.Id}/{serviceId}")).StatusCode);

        var regranted = await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId });

        Assert.Equal(HttpStatusCode.Created, regranted.StatusCode);
    }

    [Fact]
    public async Task QualificationContract_AnswersQualifiedRevokedAndUnknownOperator()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "director@example.org", StaffRoles.HealthDirector, 714);
        var member = await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 715);
        var revokedMember = await SignedInClient.CreateActiveUserAsync(factory, "revoked@example.org", StaffRoles.Operator, 716);
        var serviceId = await RegisterServiceAsync(factory, "Piove di Sacco Attrezzata");
        using var client = await SignedInClient.ForAsync(factory, "director@example.org");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = member.Id, serviceId })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(QualificationsRoute, new { operatorId = revokedMember.Id, serviceId })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{QualificationsRoute}/{revokedMember.Id}/{serviceId}")).StatusCode);

        // The contract is scoped (it reads the DbContext), so consumers resolve it per scope.
        using var scope = factory.Services.CreateScope();
        var contract = scope.ServiceProvider.GetRequiredService<IOperatorQualificationQuery>();
        var service = new ServiceId(serviceId);

        Assert.True(await contract.IsQualifiedAsync(new OperatorId(member.Id), service, CancellationToken.None));
        Assert.False(await contract.IsQualifiedAsync(new OperatorId(revokedMember.Id), service, CancellationToken.None));
        Assert.False(await contract.IsQualifiedAsync(OperatorId.New(), service, CancellationToken.None));
    }

    [Theory]
    [InlineData("POST", "/api/staff/services")]
    [InlineData("POST", "/api/staff/qualifications")]
    [InlineData("DELETE", "/api/staff/qualifications/00000000-0000-0000-0000-000000000001/00000000-0000-0000-0000-000000000002")]
    public async Task QualificationAndServiceEndpoints_AnonymousIsUnauthenticated_AndOperatorIsForbidden(string method, string route)
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        await SignedInClient.CreateActiveUserAsync(factory, "member@example.org", StaffRoles.Operator, 717);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var member = await SignedInClient.ForAsync(factory, "member@example.org");

        var anonymousResponse = await SendAsync(anonymous, method, route);
        var operatorResponse = await SendAsync(member, method, route);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, operatorResponse.StatusCode);
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string route) =>
        method == "DELETE"
            ? client.DeleteAsync(route)
            : client.PostAsJsonAsync(route, new { name = "Any", operatorId = Guid.Empty, serviceId = Guid.Empty });

    private static async Task<Guid> RegisterServiceAsync(WebApplicationFactory<Program> factory, string name)
    {
        using var director = await SignedInClient.ForAsync(factory, "director@example.org");
        var response = await director.PostAsJsonAsync(ServicesRoute, new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("serviceId").GetGuid();
    }
}
