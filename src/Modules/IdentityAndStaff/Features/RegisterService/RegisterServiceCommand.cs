using Mediator;

namespace IdentityAndStaff.Features.RegisterService;

/// <summary>Registers an operational service. Requires the HealthDirector role at the endpoint.</summary>
public sealed record RegisterServiceCommand(string? Name) : IRequest<RegisterServiceResponse>;

public sealed record RegisterServiceResponse(Guid ServiceId);
