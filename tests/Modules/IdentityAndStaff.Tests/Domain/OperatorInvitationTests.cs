using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.Invitations;
using Xunit;

namespace IdentityAndStaff.Tests.Domain;

public sealed class OperatorInvitationTests
{
    private static readonly DateTimeOffset Issued = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private static OperatorInvitation Issue(TimeSpan? lifetime = null) =>
        OperatorInvitation.Issue(OperatorId.New(), "hash", Issued, lifetime ?? Lifetime);

    [Fact]
    public void Issue_SetsExpiryFromLifetime()
    {
        var invitation = Issue();

        Assert.Equal(Issued + Lifetime, invitation.ExpiresAt);
        Assert.Null(invitation.ConsumedAt);
        Assert.Null(invitation.InvalidatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Issue_WithNonPositiveLifetime_IsRejected(int hours)
    {
        var error = Assert.Throws<ValidationFailedException>(() => Issue(TimeSpan.FromHours(hours)));

        Assert.Equal("invalid_invitation_lifetime", error.ErrorCode);
    }

    [Fact]
    public void Issue_WithLifetimeAboveFortyEightHours_IsRejected()
    {
        var error = Assert.Throws<ValidationFailedException>(() => Issue(TimeSpan.FromHours(72)));

        Assert.Equal("invalid_invitation_lifetime", error.ErrorCode);
    }

    [Fact]
    public void Issue_WithExactlyFortyEightHours_IsAccepted()
    {
        var invitation = Issue(TimeSpan.FromHours(48));

        Assert.Equal(Issued.AddHours(48), invitation.ExpiresAt);
    }

    [Fact]
    public void IsUsable_BeforeExpiry_IsTrue()
    {
        var invitation = Issue();

        Assert.True(invitation.IsUsable(invitation.ExpiresAt.AddMilliseconds(-1)));
    }

    [Fact]
    public void IsUsable_AtExactExpiry_IsFalse()
    {
        var invitation = Issue();

        Assert.False(invitation.IsUsable(invitation.ExpiresAt));
    }

    [Fact]
    public void Consume_SecondTime_IsRejectedWithGenericError()
    {
        var invitation = Issue();
        invitation.Consume(Issued.AddHours(1));

        var error = Assert.Throws<ValidationFailedException>(() => invitation.Consume(Issued.AddHours(2)));

        Assert.Equal("invalid_invitation", error.ErrorCode);
    }

    [Fact]
    public void Consume_AfterExpiry_IsRejectedWithGenericError()
    {
        var invitation = Issue();

        var error = Assert.Throws<ValidationFailedException>(() => invitation.Consume(invitation.ExpiresAt));

        Assert.Equal("invalid_invitation", error.ErrorCode);
        Assert.Null(invitation.ConsumedAt);
    }

    [Fact]
    public void Invalidate_MakesInvitationUnusable()
    {
        var invitation = Issue();

        invitation.Invalidate(Issued.AddHours(1));

        Assert.False(invitation.IsUsable(Issued.AddHours(2)));
        Assert.Equal("invalid_invitation", Assert.Throws<ValidationFailedException>(() => invitation.Consume(Issued.AddHours(2))).ErrorCode);
    }

    [Fact]
    public void Invalidate_IsIdempotentAndKeepsFirstTimestamp()
    {
        var invitation = Issue();
        invitation.Invalidate(Issued.AddHours(1));

        invitation.Invalidate(Issued.AddHours(5));

        Assert.Equal(Issued.AddHours(1), invitation.InvalidatedAt);
    }
}
