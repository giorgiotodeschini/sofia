using FluentValidation;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.ValueObjects;

namespace IdentityAndStaff.Features.RegisterOperator;

public sealed class RegisterOperatorValidator : AbstractValidator<RegisterOperatorCommand>
{
    public RegisterOperatorValidator()
    {
        RuleFor(command => command.FirstName)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("First name is required.")
            .MaximumLength(PersonName.MaximumLength).WithMessage($"First name must be at most {PersonName.MaximumLength} characters.");

        RuleFor(command => command.LastName)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Last name is required.")
            .MaximumLength(PersonName.MaximumLength).WithMessage($"Last name must be at most {PersonName.MaximumLength} characters.");

        RuleFor(command => command.FiscalCode)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Fiscal code is required.")
            .Must(FiscalCode.IsWellFormed).WithMessage("Fiscal code must be 16 characters in the Codice Fiscale layout.");

        RuleFor(command => command.VatNumber)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("VAT number is required.")
            .Must(VatNumber.IsWellFormed).WithMessage("VAT number must be exactly 11 digits.");

        RuleFor(command => command.Email)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.");

        // Registration can only grant the Operator role; the HealthDirector role is never granted here.
        RuleFor(command => command.Roles)
            .Must(roles => roles is null || roles.All(role => string.Equals(role, StaffRoles.Operator, StringComparison.Ordinal)))
            .WithMessage($"Only the {StaffRoles.Operator} role can be requested at registration.");
    }
}
