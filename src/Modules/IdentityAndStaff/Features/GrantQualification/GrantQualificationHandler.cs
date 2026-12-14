using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.Qualifications;
using IdentityAndStaff.Infrastructure.Persistence;
using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Features.GrantQualification;

internal sealed class GrantQualificationHandler(
    UserManager<ApplicationUser> userManager,
    StaffDbContext db,
    TimeProvider timeProvider)
    : IRequestHandler<GrantQualificationCommand, GrantQualificationResponse>
{
    public async ValueTask<GrantQualificationResponse> Handle(GrantQualificationCommand command, CancellationToken cancellationToken)
    {
        var operatorId = new OperatorId(command.OperatorId);
        var serviceId = new ServiceId(command.ServiceId);

        // Operators are owned by Identity, so the handler checks existence against the user table.
        if (await userManager.FindByIdAsync(operatorId.Value.ToString()) is null)
        {
            throw new NotFoundException("operator_not_found", "The operator does not exist.");
        }

        if (!await db.Services.AnyAsync(service => service.Id == serviceId, cancellationToken))
        {
            throw new NotFoundException("service_not_found", "The service does not exist.");
        }

        if (await db.OperatorServiceQualifications.AnyAsync(
                existing => existing.OperatorId == operatorId && existing.ServiceId == serviceId && existing.RevokedAt == null,
                cancellationToken))
        {
            throw new ConflictException("qualification_already_active", "An active qualification already exists for this operator and service.");
        }

        var qualification = OperatorServiceQualification.Grant(
            operatorId,
            serviceId,
            new OperatorId(command.GrantedBy),
            timeProvider.GetUtcNow());

        db.OperatorServiceQualifications.Add(qualification);
        await db.SaveStaffChangesAsync(cancellationToken);

        return new GrantQualificationResponse(qualification.Id);
    }
}
