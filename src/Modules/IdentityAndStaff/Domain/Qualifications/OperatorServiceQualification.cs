using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;

namespace IdentityAndStaff.Domain.Qualifications;

/// <summary>
/// Authorization of one operator to work on one service (abilitation). Revoked records are kept for traceability.
/// </summary>
public sealed class OperatorServiceQualification
{
    // Parameterless constructor for EF Core materialization.
    private OperatorServiceQualification()
    {
    }

    public Guid Id { get; private set; }

    public OperatorId OperatorId { get; private set; }

    public ServiceId ServiceId { get; private set; }

    public OperatorId GrantedBy { get; private set; }

    public DateTimeOffset GrantedAt { get; private set; }

    public OperatorId? RevokedBy { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null;

    public static OperatorServiceQualification Grant(
        OperatorId operatorId,
        ServiceId serviceId,
        OperatorId grantedBy,
        DateTimeOffset now) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            OperatorId = operatorId,
            ServiceId = serviceId,
            GrantedBy = grantedBy,
            GrantedAt = now,
        };

    /// <summary>Revokes an active qualification. Revoking an inactive one is a not-found error.</summary>
    public void Revoke(OperatorId revokedBy, DateTimeOffset now)
    {
        if (!IsActive)
        {
            throw new NotFoundException("qualification_not_active", "No active qualification exists for this operator and service.");
        }

        RevokedBy = revokedBy;
        RevokedAt = now;
    }
}
