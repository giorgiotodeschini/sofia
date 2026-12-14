using FluentValidation;
using IdentityAndStaff.Domain.Services;

namespace IdentityAndStaff.Features.RegisterService;

public sealed class RegisterServiceValidator : AbstractValidator<RegisterServiceCommand>
{
    public RegisterServiceValidator()
    {
        RuleFor(command => command.Name)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Service name is required.")
            .MaximumLength(Service.MaximumNameLength).WithMessage($"Service name must be at most {Service.MaximumNameLength} characters.");
    }
}
