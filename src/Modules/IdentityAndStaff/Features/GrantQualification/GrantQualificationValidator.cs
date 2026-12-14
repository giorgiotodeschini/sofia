using FluentValidation;

namespace IdentityAndStaff.Features.GrantQualification;

public sealed class GrantQualificationValidator : AbstractValidator<GrantQualificationCommand>
{
    public GrantQualificationValidator()
    {
        RuleFor(command => command.OperatorId).NotEqual(Guid.Empty).WithMessage("The operator identifier is required.");
        RuleFor(command => command.ServiceId).NotEqual(Guid.Empty).WithMessage("The service identifier is required.");
    }
}
