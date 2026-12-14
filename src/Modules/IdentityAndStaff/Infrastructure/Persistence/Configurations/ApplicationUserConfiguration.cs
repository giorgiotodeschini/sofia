using IdentityAndStaff.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityAndStaff.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.FirstName)
            .HasConversion(StaffValueConverters.PersonNameConverter)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(user => user.LastName)
            .HasConversion(StaffValueConverters.PersonNameConverter)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(user => user.FiscalCode)
            .HasConversion(StaffValueConverters.FiscalCodeConverter)
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(user => user.VatNumber)
            .HasConversion(StaffValueConverters.VatNumberConverter)
            .HasMaxLength(11)
            .IsRequired();

        builder.Property(user => user.RegisteredAt).IsRequired();

        // Derived members are not persisted.
        builder.Ignore(user => user.OperatorId);
        builder.Ignore(user => user.IsPendingActivation);

        // One account per fiscal code and per VAT number (design D8).
        builder.HasIndex(user => user.FiscalCode)
            .IsUnique()
            .HasDatabaseName("IX_Users_FiscalCode");

        builder.HasIndex(user => user.VatNumber)
            .IsUnique()
            .HasDatabaseName("IX_Users_VatNumber");

        // Identity's email index is non-unique by default; the domain requires one account per email.
        builder.HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("EmailIndex");
    }
}
