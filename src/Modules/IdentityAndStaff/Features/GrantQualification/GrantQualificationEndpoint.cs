using System.Security.Claims;
using IdentityAndStaff.Infrastructure.Endpoints;
using IdentityAndStaff.Infrastructure.Identity;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.GrantQualification;

public sealed record GrantQualificationRequest(Guid OperatorId, Guid ServiceId);

internal sealed class GrantQualificationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/staff/qualifications", GrantAsync)
            .RequireAuthorization(StaffPolicies.HealthDirectorOnly)
            .WithName("GrantQualification")
            .WithTags("Staff");

    private static async Task<IResult> GrantAsync(
        GrantQualificationRequest request,
        ClaimsPrincipal caller,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var granter = Guid.Parse(caller.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The session has no user identifier."));

        var response = await mediator.Send(new GrantQualificationCommand(request.OperatorId, request.ServiceId, granter), cancellationToken);
        return Results.Json(response, statusCode: StatusCodes.Status201Created);
    }
}
