using Mediator;

namespace IdentityAndStaff.Features.GrantQualification;

/// <summary>Grants an operator a qualification for a service. <see cref="GrantedBy"/> is the authenticated HealthDirector.</summary>
public sealed record GrantQualificationCommand(Guid OperatorId, Guid ServiceId, Guid GrantedBy) : IRequest<GrantQualificationResponse>;

public sealed record GrantQualificationResponse(Guid QualificationId);
