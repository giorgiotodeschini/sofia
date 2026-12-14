using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;

namespace IdentityAndStaff.Domain.Invitations;

/// <summary>
/// Single-use, time-bounded activation invitation. Only the SHA-256 hash of the token is stored (design D3).
/// An invitation is usable while it is unconsumed, not invalidated, and strictly before <see cref="ExpiresAt"/>.
/// </summary>
public sealed class OperatorInvitation
{
    /// <summary>Hard upper bound for the configured invitation lifetime.</summary>
    public static readonly TimeSpan MaximumLifetime = TimeSpan.FromHours(48);

    // Parameterless constructor for EF Core materialization.
    private OperatorInvitation()
    {
    }

    public Guid Id { get; private set; }

    public OperatorId OperatorId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset IssuedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? ConsumedAt { get; private set; }

    public DateTimeOffset? InvalidatedAt { get; private set; }

    public static OperatorInvitation Issue(
        OperatorId operatorId,
        string tokenHash,
        DateTimeOffset now,
        TimeSpan lifetime)
    {
        if (lifetime <= TimeSpan.Zero || lifetime > MaximumLifetime)
        {
            throw new ValidationFailedException(
                "invalid_invitation_lifetime",
                $"Invitation lifetime must be greater than zero and at most {MaximumLifetime.TotalHours} hours.",
                "lifetime");
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ValidationFailedException("invitation_token_hash_required", "A token hash is required.", "token");
        }

        return new OperatorInvitation
        {
            Id = Guid.CreateVersion7(),
            OperatorId = operatorId,
            TokenHash = tokenHash,
            IssuedAt = now,
            ExpiresAt = now + lifetime,
        };
    }

    /// <summary>True when the invitation can still activate the account at <paramref name="now"/>.</summary>
    public bool IsUsable(DateTimeOffset now) =>
        ConsumedAt is null && InvalidatedAt is null && now < ExpiresAt;

    /// <summary>Consumes the invitation. Any unusable state raises the same generic error.</summary>
    public void Consume(DateTimeOffset now)
    {
        if (!IsUsable(now))
        {
            throw new ValidationFailedException("invalid_invitation", "The invitation is not valid.", "token");
        }

        ConsumedAt = now;
    }

    /// <summary>Invalidates the invitation, for example when a newer one is issued. Idempotent.</summary>
    public void Invalidate(DateTimeOffset now) => InvalidatedAt ??= now;
}
