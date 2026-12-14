using FluentValidation;

namespace IdentityAndStaff.Features.EnableTwoFactor;

public sealed class EnableTwoFactorValidator : AbstractValidator<EnableTwoFactorCommand>
{
    public EnableTwoFactorValidator()
    {
        RuleFor(command => command.Code)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("The authenticator code is required.")
            .Matches("^[0-9]{6}$").WithMessage("The authenticator code must be 6 digits.");
    }
}
