using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Infrastructure.Invitations;
using IdentityAndStaff.Infrastructure.Persistence;
using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityAndStaff.Features.ActivateOperatorAccount;

/// <summary>
/// Activation order matters (design D3): the password is validated before the token is consumed, so a rejected
/// password leaves the invitation usable. The consume and the password write share one transaction, so a failed
/// password write never leaves a consumed token behind.
/// </summary>
internal sealed class ActivateOperatorAccountHandler(
    StaffDbContext db,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider)
    : IRequestHandler<ActivateOperatorAccountCommand, ActivateOperatorAccountResponse>
{
    public async ValueTask<ActivateOperatorAccountResponse> Handle(ActivateOperatorAccountCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var tokenHash = InvitationTokens.Hash(command.Token!);

        var invitation = await db.OperatorInvitations.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);
        var user = invitation is null
            ? null
            : await userManager.FindByIdAsync(invitation.OperatorId.Value.ToString());

        // Unknown, expired, used, invalidated, and already-active cases all share one generic error.
        if (invitation is null || user is null || !invitation.IsUsable(now) || !user.IsPendingActivation)
        {
            throw InvalidInvitation();
        }

        await EnsurePasswordAcceptedAsync(user, command.Password!);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Atomic gate: only one concurrent request can consume the token (design D3).
        var consumed = await db.OperatorInvitations
            .Where(candidate => candidate.Id == invitation.Id
                && candidate.ConsumedAt == null
                && candidate.InvalidatedAt == null
                && candidate.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.ConsumedAt, now), cancellationToken);

        if (consumed == 0)
        {
            throw InvalidInvitation();
        }

        user.Activate();
        var passwordSet = await userManager.AddPasswordAsync(user, command.Password!);
        if (!passwordSet.Succeeded)
        {
            throw new ValidationFailedException(
                "password_rejected",
                passwordSet.Errors.First().Description,
                "password");
        }

        await transaction.CommitAsync(cancellationToken);
        return new ActivateOperatorAccountResponse(user.Id);
    }

    private async Task EnsurePasswordAcceptedAsync(ApplicationUser user, string password)
    {
        var errors = new List<string>();
        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, user, password);
            errors.AddRange(result.Errors.Select(error => error.Description));
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(
                "password_rejected",
                errors[0],
                "password",
                new Dictionary<string, string[]> { ["password"] = errors.ToArray() });
        }
    }

    private static ValidationFailedException InvalidInvitation() =>
        new("invalid_invitation", "The invitation is not valid.", "token");
}
