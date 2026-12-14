using System.Collections.Concurrent;
using IdentityAndStaff.Infrastructure.Invitations;

namespace IdentityAndStaff.IntegrationTests.Hosting;

/// <summary>Captures delivered invitation links so tests can assert on deliveries and reuse the tokens.</summary>
public sealed class InvitationDeliveryRecorder : IInvitationDelivery
{
    private readonly ConcurrentQueue<(string Email, Uri Link)> _deliveries = new();

    public Task DeliverAsync(string recipientEmail, Uri activationLink, CancellationToken cancellationToken)
    {
        _deliveries.Enqueue((recipientEmail, activationLink));
        return Task.CompletedTask;
    }

    public int Count => _deliveries.Count;

    public (string Email, Uri Link) Last => _deliveries.Last();

    public static string TokenOf(Uri link) =>
        System.Web.HttpUtility.ParseQueryString(link.Query)["token"]!;
}
