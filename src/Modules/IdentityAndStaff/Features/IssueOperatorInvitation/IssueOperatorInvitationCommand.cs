using Mediator;

namespace IdentityAndStaff.Features.IssueOperatorInvitation;

/// <summary>Issues an activation invitation for a pending operator. Requires the HealthDirector role at the endpoint.</summary>
public sealed record IssueOperatorInvitationCommand(Guid OperatorId) : IRequest<IssueOperatorInvitationResponse>;

/// <summary>
/// Response to the issuing request. The activation link is the only place the plain token is returned (design D3).
/// </summary>
public sealed record IssueOperatorInvitationResponse(Guid InvitationId, DateTimeOffset ExpiresAt, string ActivationLink);
