using IdentityAndStaff.Infrastructure.Endpoints;
using IdentityAndStaff.Infrastructure.Identity;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.RegisterService;

public sealed record RegisterServiceRequest(string? Name);

internal sealed class RegisterServiceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/staff/services", RegisterAsync)
            .RequireAuthorization(StaffPolicies.HealthDirectorOnly)
            .WithName("RegisterService")
            .WithTags("Staff");

    private static async Task<IResult> RegisterAsync(RegisterServiceRequest request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new RegisterServiceCommand(request.Name), cancellationToken);
        return Results.Json(response, statusCode: StatusCodes.Status201Created);
    }
}
