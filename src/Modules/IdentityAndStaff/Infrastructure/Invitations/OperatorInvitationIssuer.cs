using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.Invitations;
using IdentityAndStaff.Infrastructure.Configuration;
using IdentityAndStaff.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IdentityAndStaff.Infrastructure.Invitations;

/// <summary>
/// Issues activation invitations. Used by the invitation slice and by the bootstrap seed, so both follow
/// the same rules: invalidate earlier invitations, store only the hash, and deliver the link.
/// </summary>
internal sealed class OperatorInvitationIssuer(
    StaffDbContext db,
    IInvitationDelivery delivery,
    TimeProvider timeProvider,
    IOptions<InvitationOptions> options)
{
    public async Task<IssuedInvitation> IssueAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        if (!user.IsPendingActivation)
        {
            throw new ConflictException("operator_already_active", "The operator account is already active.");
        }

        var now = timeProvider.GetUtcNow();
        var operatorId = user.OperatorId;

        // Earlier unused invitations are superseded (spec: re-issuing invalidates earlier tokens).
        var superseded = await db.OperatorInvitations
            .Where(invitation => invitation.OperatorId == operatorId && invitation.ConsumedAt == null && invitation.InvalidatedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var previous in superseded)
        {
            previous.Invalidate(now);
        }

        var (token, hash) = InvitationTokens.Generate();
        var invitation = OperatorInvitation.Issue(operatorId, hash, now, options.Value.Lifetime);
        db.OperatorInvitations.Add(invitation);

        // Invalidations and the new invitation commit in one transaction.
        await db.SaveStaffChangesAsync(cancellationToken);

        var activationLink = BuildActivationLink(token);
        await delivery.DeliverAsync(user.Email!, activationLink, cancellationToken);

        return new IssuedInvitation(invitation.Id, invitation.ExpiresAt, activationLink);
    }

    private Uri BuildActivationLink(string token)
    {
        var builder = new UriBuilder(options.Value.ActivationBaseUrl);
        var separator = string.IsNullOrEmpty(builder.Query) ? string.Empty : "&";
        builder.Query = builder.Query.TrimStart('?') + separator + "token=" + Uri.EscapeDataString(token);
        return builder.Uri;
    }
}

/// <summary>Result of issuing an invitation. The link is the only place the plain token appears besides delivery.</summary>
public sealed record IssuedInvitation(Guid InvitationId, DateTimeOffset ExpiresAt, Uri ActivationLink);
