using IdentityAndStaff.Domain.Invitations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityAndStaff.Infrastructure.Persistence.Configurations;

internal sealed class OperatorInvitationConfiguration : IEntityTypeConfiguration<OperatorInvitation>
{
    public void Configure(EntityTypeBuilder<OperatorInvitation> builder)
    {
        builder.HasKey(invitation => invitation.Id);

        builder.Property(invitation => invitation.OperatorId)
            .HasConversion(StaffValueConverters.OperatorIdConverter)
            .IsRequired();

        // No database foreign key to the Identity user table: its key is a Guid while OperatorId is a
        // strongly-typed wrapper, which EF Core cannot relate. Operator existence is checked by the handlers.

        // Only the SHA-256 hash (base64, 44 characters) is stored, never the token itself.
        builder.Property(invitation => invitation.TokenHash)
            .HasMaxLength(88)
            .IsRequired();

        builder.HasIndex(invitation => invitation.TokenHash).IsUnique();

        builder.HasIndex(invitation => invitation.OperatorId);

        builder.Property(invitation => invitation.IssuedAt).IsRequired();
        builder.Property(invitation => invitation.ExpiresAt).IsRequired();
    }
}
