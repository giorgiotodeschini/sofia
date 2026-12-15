using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.Qualifications;
using IdentityAndStaff.Domain.Services;
using IdentityAndStaff.Infrastructure.Persistence;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace IdentityAndStaff.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class UniqueConstraintTests(PostgresFixture fixture)
{
    private const string UniqueViolation = "23505";

    private static readonly DateTimeOffset Now = new(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly string[] EmailConstraintNames = ["EmailIndex", "UserNameIndex"];

    [Fact]
    public async Task DuplicateEmail_IsRejectedWithUniqueViolation()
    {
        await using var db = await TestDatabase.CreateMigratedContextAsync(fixture);
        db.Users.Add(StaffTestData.PendingUser("dup@example.org", StaffTestData.FiscalCodeFor(1), StaffTestData.VatNumberFor(1)));
        await db.SaveChangesAsync();
        db.Users.Add(StaffTestData.PendingUser("dup@example.org", StaffTestData.FiscalCodeFor(2), StaffTestData.VatNumberFor(2)));

        var error = await AssertUniqueViolationAsync(db);

        Assert.Contains(error.ConstraintName, EmailConstraintNames);
    }

    [Fact]
    public async Task DuplicateFiscalCode_IsRejectedWithUniqueViolation()
    {
        await using var db = await TestDatabase.CreateMigratedContextAsync(fixture);
        db.Users.Add(StaffTestData.PendingUser("a@example.org", StaffTestData.FiscalCodeFor(1), StaffTestData.VatNumberFor(1)));
        await db.SaveChangesAsync();
        db.Users.Add(StaffTestData.PendingUser("b@example.org", StaffTestData.FiscalCodeFor(1), StaffTestData.VatNumberFor(2)));

        var error = await AssertUniqueViolationAsync(db);

        Assert.Equal("IX_Users_FiscalCode", error.ConstraintName);
    }

    [Fact]
    public async Task DuplicateVatNumber_IsRejectedWithUniqueViolation()
    {
        await using var db = await TestDatabase.CreateMigratedContextAsync(fixture);
        db.Users.Add(StaffTestData.PendingUser("a@example.org", StaffTestData.FiscalCodeFor(1), StaffTestData.VatNumberFor(1)));
        await db.SaveChangesAsync();
        db.Users.Add(StaffTestData.PendingUser("b@example.org", StaffTestData.FiscalCodeFor(2), StaffTestData.VatNumberFor(1)));

        var error = await AssertUniqueViolationAsync(db);

        Assert.Equal("IX_Users_VatNumber", error.ConstraintName);
    }

    [Fact]
    public async Task DuplicateServiceName_IgnoringCase_IsRejectedWithUniqueViolation()
    {
        await using var db = await TestDatabase.CreateMigratedContextAsync(fixture);
        db.Services.Add(Service.Register("Padova Suem 1"));
        await db.SaveChangesAsync();
        db.Services.Add(Service.Register("PADOVA SUEM 1"));

        var error = await AssertUniqueViolationAsync(db);

        Assert.Equal("IX_Services_NormalizedName", error.ConstraintName);
    }

    [Fact]
    public async Task DuplicateActiveQualification_IsRejectedWithUniqueViolation()
    {
        await using var db = await TestDatabase.CreateMigratedContextAsync(fixture);
        var (operatorId, serviceId) = await SeedOperatorAndServiceAsync(db);
        db.OperatorServiceQualifications.Add(OperatorServiceQualification.Grant(operatorId, serviceId, OperatorId.New(), Now));
        await db.SaveChangesAsync();
        db.OperatorServiceQualifications.Add(OperatorServiceQualification.Grant(operatorId, serviceId, OperatorId.New(), Now));

        var error = await AssertUniqueViolationAsync(db);

        Assert.Equal("UX_Qualifications_ActivePair", error.ConstraintName);
    }

    [Fact]
    public async Task RevokedQualification_CanBeGrantedAgain()
    {
        await using var db = await TestDatabase.CreateMigratedContextAsync(fixture);
        var (operatorId, serviceId) = await SeedOperatorAndServiceAsync(db);
        var first = OperatorServiceQualification.Grant(operatorId, serviceId, OperatorId.New(), Now);
        db.OperatorServiceQualifications.Add(first);
        await db.SaveChangesAsync();
        first.Revoke(OperatorId.New(), Now.AddDays(1));
        await db.SaveChangesAsync();

        db.OperatorServiceQualifications.Add(OperatorServiceQualification.Grant(operatorId, serviceId, OperatorId.New(), Now.AddDays(2)));
        await db.SaveChangesAsync();

        Assert.Equal(2, await db.OperatorServiceQualifications.CountAsync());
        Assert.Equal(1, await db.OperatorServiceQualifications.CountAsync(q => q.RevokedAt == null));
    }

    [Fact]
    public async Task ConcurrentDuplicateRegistrations_YieldOneSuccessAndOneConflict()
    {
        await using var first = await TestDatabase.CreateMigratedContextAsync(fixture);
        var connectionString = first.Database.GetConnectionString()!;
        await using var second = TestDatabase.CreateContext(connectionString);

        first.Users.Add(StaffTestData.PendingUser("race-a@example.org", StaffTestData.FiscalCodeFor(7), StaffTestData.VatNumberFor(7)));
        second.Users.Add(StaffTestData.PendingUser("race-b@example.org", StaffTestData.FiscalCodeFor(7), StaffTestData.VatNumberFor(8)));

        var outcomes = await Task.WhenAll(
            Attempt(() => first.SaveStaffChangesAsync()),
            Attempt(() => second.SaveStaffChangesAsync()));

        Assert.Equal(1, outcomes.Count(outcome => outcome is null));
        var conflict = Assert.IsType<ConflictException>(outcomes.Single(outcome => outcome is not null));
        Assert.Equal("fiscal_code_already_registered", conflict.ErrorCode);
    }

    private static async Task<(OperatorId OperatorId, ServiceId ServiceId)> SeedOperatorAndServiceAsync(StaffDbContext db)
    {
        var user = StaffTestData.PendingUser("qualified@example.org", StaffTestData.FiscalCodeFor(50), StaffTestData.VatNumberFor(50));
        db.Users.Add(user);
        var service = Service.Register("Vigonza Suem");
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return (user.OperatorId, service.Id);
    }

    private static async Task<PostgresException> AssertUniqueViolationAsync(DbContext db)
    {
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(UniqueViolation, postgres.SqlState);
        return postgres;
    }

    private static async Task<StaffDomainException?> Attempt(Func<Task> save)
    {
        try
        {
            await save();
            return null;
        }
        catch (StaffDomainException exception)
        {
            return exception;
        }
    }
}
