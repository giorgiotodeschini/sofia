using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.ValueObjects;

namespace IdentityAndStaff.Features.RegisterOperator;

/// <summary>Explicit mapping between the registration command, the Identity-backed account, and the response.</summary>
public static class RegisterOperatorMappings
{
    public static ApplicationUser ToApplicationUser(this RegisterOperatorCommand command, DateTimeOffset now) =>
        ApplicationUser.RegisterAsPending(
            PersonName.Create(command.FirstName, "firstName"),
            PersonName.Create(command.LastName, "lastName"),
            FiscalCode.Create(command.FiscalCode),
            VatNumber.Create(command.VatNumber),
            command.Email?.Trim(),
            now);

    public static RegisterOperatorCommand ToCommand(this RegisterOperatorRequest request) =>
        new(request.FirstName, request.LastName, request.FiscalCode, request.VatNumber, request.Email, request.Roles);

    public static RegisterOperatorResponse ToResponse(this ApplicationUser user) =>
        new(user.OperatorId.Value);
}
