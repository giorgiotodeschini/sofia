using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Contracts;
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
public sealed class ActivateOperatorAccountEndpointTests(PostgresFixture fixture)
{
    private const string Route = "/api/staff/invitations/activate";
    private const string ValidPassword = "Correct-Horse-42!";

    [Fact]
    public async Task ValidInvitation_ActivatesAccount_ConsumesToken_AndSendsNoVerificationMail()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var (operatorId, token) = await IssueInvitationAsync(factory, 600);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var deliveriesBefore = factory.Deliveries.Count;

        var response = await anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(deliveriesBefore, factory.Deliveries.Count);

        await using var check = TestDatabase.CreateContext(connectionString);
        var user = await check.Users.SingleAsync(candidate => candidate.Id == operatorId);
        Assert.False(user.IsPendingActivation);
        Assert.True(user.EmailConfirmed);
        Assert.NotNull(user.PasswordHash);
        var invitation = await check.OperatorInvitations.SingleAsync(candidate => candidate.OperatorId == new OperatorId(operatorId));
        Assert.NotNull(invitation.ConsumedAt);
    }

    [Fact]
    public async Task PasswordRejectedByPolicy_LeavesTokenUsableAndAccountPending()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var (operatorId, token) = await IssueInvitationAsync(factory, 601);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var rejected = await anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, "Short-1!"));

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        var problem = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("password", out _));
        await AssertStillPendingAsync(connectionString, operatorId);

        var accepted = await anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword));
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task ExpiredToken_IsRejectedWithGenericError_AndAccountStaysPending()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        var (operatorId, token) = await IssueInvitationAsync(factory, 610);
        await ExpireInvitationAsync(connectionString, operatorId);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword));

        await AssertGenericInvalidInvitationAsync(response);
        await AssertStillPendingAsync(connectionString, operatorId);
    }

    [Fact]
    public async Task ReusedToken_IsRejectedWithGenericError()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        var (_, token) = await IssueInvitationAsync(factory, 620);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.OK, (await anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword))).StatusCode);

        var response = await anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword));

        await AssertGenericInvalidInvitationAsync(response);
    }

    [Fact]
    public async Task UnknownToken_IsRejectedWithGenericError()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await anonymous.PostAsJsonAsync(Route, new ActivateRequest("unknown-token-value-0000000000000000000", ValidPassword));

        await AssertGenericInvalidInvitationAsync(response);
    }

    [Fact]
    public async Task ExpiredReusedAndUnknownTokens_ReturnIdenticalErrorBodies()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;
        using var factory = new StaffWebApplicationFactory(connectionString);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var (expiredOperator, expiredToken) = await IssueInvitationAsync(factory, 630);
        await ExpireInvitationAsync(connectionString, expiredOperator);

        var (_, reusedToken) = await IssueInvitationAsync(factory, 631);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.PostAsJsonAsync(Route, new ActivateRequest(reusedToken, ValidPassword))).StatusCode);

        var expired = await GenericErrorBodyAsync(anonymous, expiredToken);
        var reused = await GenericErrorBodyAsync(anonymous, reusedToken);
        var unknown = await GenericErrorBodyAsync(anonymous, "unknown-token-value-0000000000000000000000");

        Assert.Equal(expired, reused);
        Assert.Equal(expired, unknown);
    }

    [Fact]
    public async Task ConcurrentActivationsWithSameToken_SucceedExactlyOnce()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        using var factory = new StaffWebApplicationFactory(database.Database.GetConnectionString()!);
        var (_, token) = await IssueInvitationAsync(factory, 640);
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var responses = await Task.WhenAll(
            anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword)),
            anonymous.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword)));

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
    }

    private sealed record ActivateRequest(string Token, string Password);

    /// <summary>
    /// Creates a pending operator and a HealthDirector, issues an invitation through the endpoint,
    /// and returns the operator id with the token taken from the delivered link.
    /// Director numbers are offset by 300 so fiscal codes stay unique and three digits long.
    /// </summary>
    private static async Task<(Guid OperatorId, string Token)> IssueInvitationAsync(StaffWebApplicationFactory factory, int number)
    {
        var directorEmail = $"director{number}@example.org";
        await SignedInClient.CreateActiveUserAsync(factory, directorEmail, StaffRoles.HealthDirector, number + 300);

        Guid operatorId;
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var pending = StaffTestData.PendingUser($"candidate{number}@example.org", StaffTestData.FiscalCodeFor(number), StaffTestData.VatNumberFor(number));
            Assert.True((await users.CreateAsync(pending)).Succeeded);
            Assert.True((await users.AddToRoleAsync(pending, StaffRoles.Operator)).Succeeded);
            operatorId = pending.Id;
        }

        using var director = await SignedInClient.ForAsync(factory, directorEmail);
        var issued = await director.PostAsync($"/api/staff/operators/{operatorId}/invitations", content: null);
        Assert.Equal(HttpStatusCode.Created, issued.StatusCode);

        var (_, link) = factory.Deliveries.Last;
        return (operatorId, InvitationDeliveryRecorder.TokenOf(link));
    }

    private static async Task ExpireInvitationAsync(string connectionString, Guid operatorId)
    {
        await using var context = TestDatabase.CreateContext(connectionString);
        await context.OperatorInvitations
            .Where(invitation => invitation.OperatorId == new OperatorId(operatorId))
            .ExecuteUpdateAsync(setters => setters.SetProperty(invitation => invitation.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
    }

    private static async Task AssertStillPendingAsync(string connectionString, Guid operatorId)
    {
        await using var check = TestDatabase.CreateContext(connectionString);
        var user = await check.Users.SingleAsync(candidate => candidate.Id == operatorId);
        Assert.True(user.IsPendingActivation);
        Assert.Null(user.PasswordHash);
        Assert.Null((await check.OperatorInvitations.SingleAsync(candidate => candidate.OperatorId == new OperatorId(operatorId))).ConsumedAt);
    }

    private static async Task AssertGenericInvalidInvitationAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invalid_invitation", problem.GetProperty("errorCode").GetString());
    }

    /// <summary>Returns the problem body of a generic invalid-invitation response, without the per-request trace id.</summary>
    private static async Task<string> GenericErrorBodyAsync(HttpClient client, string token)
    {
        var response = await client.PostAsJsonAsync(Route, new ActivateRequest(token, ValidPassword));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        Assert.Equal("invalid_invitation", body["errorCode"]?.GetValue<string>());

        // traceId is unique per request; everything else must be identical for every generic failure.
        body.Remove("traceId");
        return body.ToJsonString();
    }
}
