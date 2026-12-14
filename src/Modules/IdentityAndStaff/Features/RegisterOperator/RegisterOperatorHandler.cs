using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.ValueObjects;
using IdentityAndStaff.Infrastructure.Persistence;
using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Features.RegisterOperator;

internal sealed class RegisterOperatorHandler(
    UserManager<ApplicationUser> userManager,
    StaffDbContext db,
    TimeProvider timeProvider)
    : IRequestHandler<RegisterOperatorCommand, RegisterOperatorResponse>
{
    public async ValueTask<RegisterOperatorResponse> Handle(RegisterOperatorCommand command, CancellationToken cancellationToken)
    {
        var user = command.ToApplicationUser(timeProvider.GetUtcNow());
        await EnsureUniqueAsync(user, cancellationToken);

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user);
        }
        catch (DbUpdateException exception) when (StaffDbContextExtensions.TryTranslateUniqueViolation(exception) is { } conflict)
        {
            // A concurrent registration won the race; the database unique index decided.
            throw conflict;
        }

        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                throw new ConflictException("email_already_registered", "An operator account with this email already exists.");
            }

            throw new ValidationFailedException(
                "registration_rejected",
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        var roleResult = await userManager.AddToRolesAsync(user, [StaffRoles.Operator]);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("The operator was created but the Operator role could not be assigned.");
        }

        return user.ToResponse();
    }

    /// <summary>Pre-checks fiscal code and VAT number so duplicates get a clear conflict before any write.</summary>
    private async Task EnsureUniqueAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(existing => existing.FiscalCode == user.FiscalCode, cancellationToken))
        {
            throw new ConflictException("fiscal_code_already_registered", "An operator with this fiscal code already exists.");
        }

        if (await db.Users.AnyAsync(existing => existing.VatNumber == user.VatNumber, cancellationToken))
        {
            throw new ConflictException("vat_number_already_registered", "An operator with this VAT number already exists.");
        }
    }
}
