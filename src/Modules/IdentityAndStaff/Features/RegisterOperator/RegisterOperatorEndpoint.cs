using IdentityAndStaff.Infrastructure.Endpoints;
using Microsoft.AspNetCore.Builder;
using IdentityAndStaff.Infrastructure.Identity;
using Mediator;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.RegisterOperator;

/// <summary>HTTP contract of operator registration. The body is validated by the Mediator pipeline.</summary>
public sealed record RegisterOperatorRequest(
    string? FirstName,
    string? LastName,
    string? FiscalCode,
    string? VatNumber,
    string? Email,
    IReadOnlyList<string>? Roles);

internal sealed class RegisterOperatorEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/staff/operators", RegisterAsync)
            .RequireAuthorization(StaffPolicies.HealthDirectorOnly)
            .WithName("RegisterOperator")
            .WithTags("Staff");

    private static async Task<IResult> RegisterAsync(
        RegisterOperatorRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request.ToCommand(), cancellationToken);
        return Results.Json(response, statusCode: StatusCodes.Status201Created);
    }
}
