using Mediator;

namespace IdentityAndStaff.Features.ActivateOperatorAccount;

/// <summary>Activates an operator account with an invitation token and an initial password. Anonymous by design.</summary>
public sealed record ActivateOperatorAccountCommand(string? Token, string? Password) : IRequest<ActivateOperatorAccountResponse>;

public sealed record ActivateOperatorAccountResponse(Guid OperatorId);
