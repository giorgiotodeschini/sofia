using IdentityAndStaff.Infrastructure.Endpoints;
using IdentityAndStaff.Infrastructure.Identity;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.IssueOperatorInvitation;

internal sealed class IssueOperatorInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/staff/operators/{operatorId:guid}/invitations", IssueAsync)
            .RequireAuthorization(StaffPolicies.HealthDirectorOnly)
            .WithName("IssueOperatorInvitation")
            .WithTags("Staff");

    private static async Task<IResult> IssueAsync(Guid operatorId, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new IssueOperatorInvitationCommand(operatorId), cancellationToken);
        return Results.Json(response, statusCode: StatusCodes.Status201Created);
    }
}
