namespace IdentityAndStaff.Infrastructure.Invitations;

/// <summary>
/// Registered outside Development until an email provider is configured. Fails loudly so that
/// invitations are never silently issued without being delivered.
/// </summary>
internal sealed class NotConfiguredInvitationDelivery : IInvitationDelivery
{
    public Task DeliverAsync(string recipientEmail, Uri activationLink, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("No invitation delivery provider is configured for this environment.");
}
