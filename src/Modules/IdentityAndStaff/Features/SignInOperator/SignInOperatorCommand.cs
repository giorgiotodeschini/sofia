using Mediator;

namespace IdentityAndStaff.Features.SignInOperator;

/// <summary>Signs an active operator in with email and password. Anonymous by design.</summary>
public sealed record SignInOperatorCommand(string? Email, string? Password) : IRequest<SignInOperatorResponse>;

/// <summary>Completes a sign-in that required a second factor. The first factor must already have been verified.</summary>
public sealed record SignInOperatorTwoFactorCommand(string? Code) : IRequest<SignInOperatorResponse>;

public enum SignInOutcome
{
    /// <summary>A session cookie was issued.</summary>
    Succeeded,

    /// <summary>The password was correct; a valid second factor is required before a session is issued.</summary>
    TwoFactorRequired,

    /// <summary>Wrong credentials, a pending or locked-out account, or an invalid second factor. Deliberately generic.</summary>
    InvalidCredentials,
}

public sealed record SignInOperatorResponse(SignInOutcome Outcome, Guid? OperatorId);
