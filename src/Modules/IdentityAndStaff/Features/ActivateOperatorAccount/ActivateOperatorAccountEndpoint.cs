using IdentityAndStaff.Infrastructure.Endpoints;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.ActivateOperatorAccount;

/// <summary>HTTP body of the activation request.</summary>
public sealed record ActivateOperatorAccountRequest(string? Token, string? Password);

internal sealed class ActivateOperatorAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/staff/invitations/activate", ActivateAsync)
            .AllowAnonymous()
            .WithName("ActivateOperatorAccount")
            .WithTags("Staff");

    private static async Task<IResult> ActivateAsync(
        ActivateOperatorAccountRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new ActivateOperatorAccountCommand(request.Token, request.Password), cancellationToken);
        return Results.Json(response, statusCode: StatusCodes.Status200OK);
    }
}
