namespace IdentityAndStaff.Infrastructure.Invitations;

/// <summary>
/// Port that delivers an activation link to an operator. The production email provider is not part of this change.
/// </summary>
public interface IInvitationDelivery
{
    Task DeliverAsync(string recipientEmail, Uri activationLink, CancellationToken cancellationToken);
}
