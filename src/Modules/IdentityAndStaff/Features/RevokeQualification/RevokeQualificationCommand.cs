using Mediator;

namespace IdentityAndStaff.Features.RevokeQualification;

/// <summary>Revokes the active qualification for an operator and service. Revoked records are kept.</summary>
public sealed record RevokeQualificationCommand(Guid OperatorId, Guid ServiceId, Guid RevokedBy) : IRequest<RevokeQualificationResponse>;

public sealed record RevokeQualificationResponse(Guid QualificationId);
