using IdentityAndStaff.Domain.Accounts;
using Mediator;
using Microsoft.AspNetCore.Identity;

namespace IdentityAndStaff.Features.SignInOperator;

/// <summary>
/// Delegates credential checks, lockout, pending-account rejection, and 2FA routing to Identity's SignInManager.
/// Every failure maps to the same outcome so the response does not reveal which check failed.
/// </summary>
internal sealed class SignInOperatorHandler(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<SignInOperatorCommand, SignInOperatorResponse>,
      IRequestHandler<SignInOperatorTwoFactorCommand, SignInOperatorResponse>
{
    public async ValueTask<SignInOperatorResponse> Handle(SignInOperatorCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(command.Email!.Trim());
        if (user is null)
        {
            return new SignInOperatorResponse(SignInOutcome.InvalidCredentials, null);
        }

        // lockoutOnFailure: repeated wrong passwords lock the account (design D4).
        var result = await signInManager.PasswordSignInAsync(user, command.Password!, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return new SignInOperatorResponse(SignInOutcome.Succeeded, user.OperatorId.Value);
        }

        if (result.RequiresTwoFactor)
        {
            return new SignInOperatorResponse(SignInOutcome.TwoFactorRequired, null);
        }

        // Wrong password, not allowed (pending activation), or locked out: all generic.
        return new SignInOperatorResponse(SignInOutcome.InvalidCredentials, null);
    }

    public async ValueTask<SignInOperatorResponse> Handle(SignInOperatorTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            return new SignInOperatorResponse(SignInOutcome.InvalidCredentials, null);
        }

        var result = await signInManager.TwoFactorAuthenticatorSignInAsync(command.Code!, isPersistent: false, rememberClient: false);

        return result.Succeeded
            ? new SignInOperatorResponse(SignInOutcome.Succeeded, user.OperatorId.Value)
            : new SignInOperatorResponse(SignInOutcome.InvalidCredentials, null);
    }
}
