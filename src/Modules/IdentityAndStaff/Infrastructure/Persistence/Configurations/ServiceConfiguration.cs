using IdentityAndStaff.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityAndStaff.Infrastructure.Persistence.Configurations;

internal sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.HasKey(service => service.Id);

        builder.Property(service => service.Id)
            .HasConversion(StaffValueConverters.ServiceIdConverter);

        builder.Property(service => service.Name)
            .HasMaxLength(Service.MaximumNameLength)
            .IsRequired();

        builder.Property(service => service.NormalizedName)
            .HasMaxLength(Service.MaximumNameLength)
            .IsRequired();

        // Case-insensitive uniqueness of service names (design D8).
        builder.HasIndex(service => service.NormalizedName)
            .IsUnique()
            .HasDatabaseName("IX_Services_NormalizedName");
    }
}
