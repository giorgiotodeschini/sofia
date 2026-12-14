using IdentityAndStaff.Infrastructure.Endpoints;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Features.SignInOperator;

public sealed record SignInOperatorRequest(string? Email, string? Password);

public sealed record SignInOperatorTwoFactorRequest(string? Code);

internal sealed class SignInOperatorEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/staff/sessions", SignInAsync)
            .AllowAnonymous()
            .WithName("SignInOperator")
            .WithTags("Staff");

        endpoints.MapPost("/api/staff/sessions/two-factor", CompleteTwoFactorAsync)
            .AllowAnonymous()
            .WithName("CompleteOperatorTwoFactorSignIn")
            .WithTags("Staff");
    }

    private static async Task<IResult> SignInAsync(SignInOperatorRequest request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new SignInOperatorCommand(request.Email, request.Password), cancellationToken);
        return ToResult(response);
    }

    private static async Task<IResult> CompleteTwoFactorAsync(SignInOperatorTwoFactorRequest request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new SignInOperatorTwoFactorCommand(request.Code), cancellationToken);
        return ToResult(response);
    }

    private static IResult ToResult(SignInOperatorResponse response) => response.Outcome switch
    {
        SignInOutcome.Succeeded => Results.Json(new { requiresTwoFactor = false, response.OperatorId }),
        SignInOutcome.TwoFactorRequired => Results.Json(new { requiresTwoFactor = true }),
        _ => Results.Problem(
            title: "Invalid credentials",
            detail: "The email, password, or authenticator code is not valid.",
            statusCode: StatusCodes.Status401Unauthorized,
            extensions: new Dictionary<string, object?> { ["errorCode"] = "invalid_credentials" }),
    };
}
