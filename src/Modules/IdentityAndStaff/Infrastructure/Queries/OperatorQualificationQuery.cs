using IdentityAndStaff.Contracts;
using IdentityAndStaff.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Infrastructure.Queries;

internal sealed class OperatorQualificationQuery(StaffDbContext db) : IOperatorQualificationQuery
{
    public Task<bool> IsQualifiedAsync(OperatorId operatorId, ServiceId serviceId, CancellationToken cancellationToken) =>
        db.OperatorServiceQualifications.AnyAsync(
            qualification => qualification.OperatorId == operatorId
                && qualification.ServiceId == serviceId
                && qualification.RevokedAt == null,
            cancellationToken);
}
