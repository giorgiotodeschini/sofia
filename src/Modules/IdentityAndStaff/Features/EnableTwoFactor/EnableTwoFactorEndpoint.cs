using System.Security.Claims;
using IdentityAndStaff.Infrastructure.Endpoints;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.EnableTwoFactor;

public sealed record EnableTwoFactorRequest(string? Code);

/// <summary>Two-factor setup for the signed-in operator. Acts only on the caller's own account.</summary>
internal sealed class EnableTwoFactorEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/staff/account/two-factor/setup", SetupAsync)
            .RequireAuthorization()
            .WithName("SetupTwoFactor")
            .WithTags("Staff");

        endpoints.MapPost("/api/staff/account/two-factor", EnableAsync)
            .RequireAuthorization()
            .WithName("EnableTwoFactor")
            .WithTags("Staff");
    }

    private static async Task<IResult> SetupAsync(ClaimsPrincipal caller, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new EnableTwoFactorSetupCommand(CallerId(caller)), cancellationToken);
        return Results.Json(response);
    }

    private static async Task<IResult> EnableAsync(
        EnableTwoFactorRequest request,
        ClaimsPrincipal caller,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new EnableTwoFactorCommand(CallerId(caller), request.Code), cancellationToken);
        return Results.Json(response);
    }

    private static Guid CallerId(ClaimsPrincipal caller) =>
        Guid.Parse(caller.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The session has no user identifier."));
}
