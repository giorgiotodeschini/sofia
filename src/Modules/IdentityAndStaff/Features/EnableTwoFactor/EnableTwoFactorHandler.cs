using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using Mediator;
using Microsoft.AspNetCore.Identity;

namespace IdentityAndStaff.Features.EnableTwoFactor;

internal sealed class EnableTwoFactorHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<EnableTwoFactorSetupCommand, TwoFactorSetupResponse>,
      IRequestHandler<EnableTwoFactorCommand, EnableTwoFactorResponse>
{
    public async ValueTask<TwoFactorSetupResponse> Handle(EnableTwoFactorSetupCommand command, CancellationToken cancellationToken)
    {
        var user = await LoadAsync(command.OperatorId);

        // Re-keying an account that already relies on 2FA would lock its owner out.
        if (await userManager.GetTwoFactorEnabledAsync(user))
        {
            throw new ConflictException("two_factor_already_enabled", "Two-factor authentication is already enabled.");
        }

        await userManager.ResetAuthenticatorKeyAsync(user);
        var key = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("The authenticator key could not be created.");

        return new TwoFactorSetupResponse(key);
    }

    public async ValueTask<EnableTwoFactorResponse> Handle(EnableTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var user = await LoadAsync(command.OperatorId);

        var codeIsValid = await userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, command.Code!);
        if (!codeIsValid)
        {
            // Nothing is changed when the code is wrong.
            throw new ValidationFailedException("invalid_two_factor_code", "The authenticator code is not valid.", "code");
        }

        var enabled = await userManager.SetTwoFactorEnabledAsync(user, true);
        if (!enabled.Succeeded)
        {
            throw new InvalidOperationException("Two-factor authentication could not be enabled.");
        }

        return new EnableTwoFactorResponse(true);
    }

    private async Task<ApplicationUser> LoadAsync(Guid operatorId) =>
        await userManager.FindByIdAsync(new OperatorId(operatorId).Value.ToString())
            ?? throw new NotFoundException("operator_not_found", "The operator does not exist.");
}
