using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.Qualifications;
using IdentityAndStaff.Infrastructure.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Features.RevokeQualification;

internal sealed class RevokeQualificationHandler(StaffDbContext db, TimeProvider timeProvider)
    : IRequestHandler<RevokeQualificationCommand, RevokeQualificationResponse>
{
    public async ValueTask<RevokeQualificationResponse> Handle(RevokeQualificationCommand command, CancellationToken cancellationToken)
    {
        var operatorId = new OperatorId(command.OperatorId);
        var serviceId = new ServiceId(command.ServiceId);

        var qualification = await db.OperatorServiceQualifications
            .SingleOrDefaultAsync(
                existing => existing.OperatorId == operatorId && existing.ServiceId == serviceId && existing.RevokedAt == null,
                cancellationToken)
            ?? throw new NotFoundException("qualification_not_active", "No active qualification exists for this operator and service.");

        qualification.Revoke(new OperatorId(command.RevokedBy), timeProvider.GetUtcNow());
        await db.SaveStaffChangesAsync(cancellationToken);

        return new RevokeQualificationResponse(qualification.Id);
    }
}
