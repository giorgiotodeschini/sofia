using FluentValidation;
using IdentityAndStaff.Infrastructure.Identity;

namespace IdentityAndStaff.Features.ActivateOperatorAccount;

public sealed class ActivateOperatorAccountValidator : AbstractValidator<ActivateOperatorAccountCommand>
{
    public const int MinimumPasswordLength = 12;

    public ActivateOperatorAccountValidator()
    {
        RuleFor(command => command.Token)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("The invitation token is required.");

        RuleFor(command => command.Password)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("A password is required.")
            .MinimumLength(MinimumPasswordLength).WithMessage($"The password must be at least {MinimumPasswordLength} characters.")
            .MaximumLength(EmailAndLengthPasswordValidator.MaximumLength).WithMessage($"The password must be at most {EmailAndLengthPasswordValidator.MaximumLength} characters.");
    }
}
