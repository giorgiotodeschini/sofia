using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.Services;
using IdentityAndStaff.Infrastructure.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Features.RegisterService;

internal sealed class RegisterServiceHandler(StaffDbContext db) : IRequestHandler<RegisterServiceCommand, RegisterServiceResponse>
{
    public async ValueTask<RegisterServiceResponse> Handle(RegisterServiceCommand command, CancellationToken cancellationToken)
    {
        var service = Service.Register(command.Name);

        // Case-insensitive duplicate check; the unique index on NormalizedName still decides concurrent races.
        if (await db.Services.AnyAsync(existing => existing.NormalizedName == service.NormalizedName, cancellationToken))
        {
            throw new ConflictException("service_name_already_exists", "A service with this name already exists.");
        }

        db.Services.Add(service);
        await db.SaveStaffChangesAsync(cancellationToken);

        return new RegisterServiceResponse(service.Id.Value);
    }
}
