using System.Security.Claims;
using IdentityAndStaff.Infrastructure.Endpoints;
using IdentityAndStaff.Infrastructure.Identity;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.RevokeQualification;

internal sealed class RevokeQualificationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete("/api/staff/qualifications/{operatorId:guid}/{serviceId:guid}", RevokeAsync)
            .RequireAuthorization(StaffPolicies.HealthDirectorOnly)
            .WithName("RevokeQualification")
            .WithTags("Staff");

    private static async Task<IResult> RevokeAsync(
        Guid operatorId,
        Guid serviceId,
        ClaimsPrincipal caller,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var revoker = Guid.Parse(caller.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The session has no user identifier."));

        await mediator.Send(new RevokeQualificationCommand(operatorId, serviceId, revoker), cancellationToken);
        return Results.NoContent();
    }
}
