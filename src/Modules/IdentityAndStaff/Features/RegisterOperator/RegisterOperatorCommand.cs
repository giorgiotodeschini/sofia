using Mediator;

namespace IdentityAndStaff.Features.RegisterOperator;

/// <summary>Registers a pending operator account. Requires the HealthDirector role at the endpoint.</summary>
public sealed record RegisterOperatorCommand(
    string? FirstName,
    string? LastName,
    string? FiscalCode,
    string? VatNumber,
    string? Email,
    IReadOnlyList<string>? Roles) : IRequest<RegisterOperatorResponse>;

public sealed record RegisterOperatorResponse(Guid OperatorId);
