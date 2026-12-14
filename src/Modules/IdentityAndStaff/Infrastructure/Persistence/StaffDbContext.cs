using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Invitations;
using IdentityAndStaff.Domain.Qualifications;
using IdentityAndStaff.Domain.Services;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Infrastructure.Persistence;

/// <summary>
/// Persistence context of the Identity &amp; Staff module. All tables, including the ASP.NET Core
/// Identity tables, live in the <c>staff</c> schema (AGENTS.md section 3).
/// </summary>
public sealed class StaffDbContext(DbContextOptions<StaffDbContext> options)
    : IdentityDbContext<ApplicationUser, Microsoft.AspNetCore.Identity.IdentityRole<Guid>, Guid>(options)
{
    public const string SchemaName = "staff";

    public DbSet<OperatorInvitation> OperatorInvitations => Set<OperatorInvitation>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<OperatorServiceQualification> OperatorServiceQualifications => Set<OperatorServiceQualification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(SchemaName);

        // Identity configures its own tables first; the module configurations then refine them.
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(StaffDbContext).Assembly);
    }
}
