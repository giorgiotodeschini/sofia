using Microsoft.Extensions.Logging;

namespace IdentityAndStaff.Infrastructure.Invitations;

/// <summary>
/// Development-only delivery: writes the activation link to the log instead of sending email.
/// The link is a credential, so this implementation must never be registered outside Development.
/// </summary>
internal sealed partial class LoggingInvitationDelivery(ILogger<LoggingInvitationDelivery> logger) : IInvitationDelivery
{
    public Task DeliverAsync(string recipientEmail, Uri activationLink, CancellationToken cancellationToken)
    {
        LogActivationLink(logger, recipientEmail, activationLink);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "DEVELOPMENT ONLY - activation link for {RecipientEmail}: {ActivationLink}")]
    private static partial void LogActivationLink(ILogger logger, string recipientEmail, Uri activationLink);
}
