using IdentityAndStaff.Domain.Qualifications;
using IdentityAndStaff.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityAndStaff.Infrastructure.Persistence.Configurations;

internal sealed class OperatorServiceQualificationConfiguration : IEntityTypeConfiguration<OperatorServiceQualification>
{
    public void Configure(EntityTypeBuilder<OperatorServiceQualification> builder)
    {
        builder.HasKey(qualification => qualification.Id);

        builder.Property(qualification => qualification.OperatorId)
            .HasConversion(StaffValueConverters.OperatorIdConverter)
            .IsRequired();

        builder.Property(qualification => qualification.ServiceId)
            .HasConversion(StaffValueConverters.ServiceIdConverter)
            .IsRequired();

        builder.Property(qualification => qualification.GrantedBy)
            .HasConversion(StaffValueConverters.OperatorIdConverter)
            .IsRequired();

        builder.Property(qualification => qualification.RevokedBy)
            .HasConversion(StaffValueConverters.NullableOperatorIdConverter);

        // Operator references have no database foreign key (see OperatorInvitationConfiguration);
        // the handlers verify that the operator exists.

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(qualification => qualification.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // At most one active qualification per operator and service; revoked rows are kept (design D8).
        builder.HasIndex(qualification => new { qualification.OperatorId, qualification.ServiceId })
            .IsUnique()
            .HasFilter("\"RevokedAt\" IS NULL")
            .HasDatabaseName("UX_Qualifications_ActivePair");
    }
}
