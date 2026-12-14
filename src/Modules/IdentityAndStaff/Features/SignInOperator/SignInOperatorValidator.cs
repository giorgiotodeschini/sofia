using FluentValidation;

namespace IdentityAndStaff.Features.SignInOperator;

public sealed class SignInOperatorValidator : AbstractValidator<SignInOperatorCommand>
{
    public SignInOperatorValidator()
    {
        RuleFor(command => command.Email)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Email is required.");

        RuleFor(command => command.Password)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Password is required.");
    }
}

public sealed class SignInOperatorTwoFactorValidator : AbstractValidator<SignInOperatorTwoFactorCommand>
{
    public SignInOperatorTwoFactorValidator()
    {
        RuleFor(command => command.Code)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("The authenticator code is required.")
            .Matches("^[0-9]{6}$").WithMessage("The authenticator code must be 6 digits.");
    }
}
