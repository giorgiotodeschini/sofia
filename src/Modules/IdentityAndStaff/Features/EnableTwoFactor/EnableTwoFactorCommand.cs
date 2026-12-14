using Mediator;

namespace IdentityAndStaff.Features.EnableTwoFactor;

/// <summary>Creates a fresh authenticator key for the caller's own account. The key is returned once.</summary>
public sealed record EnableTwoFactorSetupCommand(Guid OperatorId) : IRequest<TwoFactorSetupResponse>;

/// <summary>Turns on 2FA for the caller's own account after a valid authenticator code.</summary>
public sealed record EnableTwoFactorCommand(Guid OperatorId, string? Code) : IRequest<EnableTwoFactorResponse>;

public sealed record TwoFactorSetupResponse(string SharedKey);

public sealed record EnableTwoFactorResponse(bool TwoFactorEnabled);
