using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Infrastructure.Persistence;
using IdentityAndStaff.IntegrationTests.Hosting;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Bootstrap;

[Collection(PostgresCollection.Name)]
public sealed class BootstrapTests(PostgresFixture fixture)
{
    private static readonly IReadOnlyDictionary<string, string?> DirectorSeed = new Dictionary<string, string?>
    {
        ["Bootstrap:HealthDirectorEmail"] = "director@example.org",
        ["Bootstrap:FirstName"] = "Giulia",
        ["Bootstrap:LastName"] = "Bianchi",
        ["Bootstrap:FiscalCode"] = "BNCGLI70A41G224X",
        ["Bootstrap:VatNumber"] = "09876543210",
    };

    [Fact]
    public async Task Bootstrap_SeedsRolesAndOneHealthDirector_AndIsIdempotentAcrossStartups()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;

        // First startup: roles, director, invitation.
        using (var firstStartup = new StaffWebApplicationFactory(connectionString, DirectorSeed))
        {
            firstStartup.CreateClient();
        }

        // Second startup against the same database: nothing new is created.
        using (var secondStartup = new StaffWebApplicationFactory(connectionString, DirectorSeed))
        {
            secondStartup.CreateClient();
        }

        await using var check = TestDatabase.CreateContext(connectionString);
        var roleNames = await check.Roles.Select(role => role.Name).OrderBy(name => name).ToListAsync();
        Assert.Equal(StaffRoles.All.OrderBy(name => name), roleNames);

        var directorRoleId = await check.Roles.Where(role => role.Name == StaffRoles.HealthDirector).Select(role => role.Id).SingleAsync();
        var directorIds = await check.UserRoles.Where(link => link.RoleId == directorRoleId).Select(link => link.UserId).ToListAsync();
        var director = Assert.Single(await check.Users.Where(user => directorIds.Contains(user.Id)).ToListAsync());

        Assert.Equal("director@example.org", director.Email);
        Assert.True(director.IsPendingActivation);
        Assert.Equal(1, await check.OperatorInvitations.CountAsync(invitation => invitation.OperatorId == director.OperatorId));
    }

    [Fact]
    public async Task Bootstrap_WithoutEmail_CreatesRolesOnly()
    {
        await using var database = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = database.Database.GetConnectionString()!;

        using (var startup = new StaffWebApplicationFactory(connectionString))
        {
            startup.CreateClient();
        }

        await using var check = TestDatabase.CreateContext(connectionString);
        Assert.Equal(2, await check.Roles.CountAsync());
        Assert.Equal(0, await check.Users.CountAsync());
    }
}
