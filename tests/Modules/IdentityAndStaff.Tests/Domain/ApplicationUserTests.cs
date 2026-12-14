using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.ValueObjects;
using Xunit;

namespace IdentityAndStaff.Tests.Domain;

public sealed class ApplicationUserTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);

    private static ApplicationUser Pending(string email = "operator@example.org") =>
        ApplicationUser.RegisterAsPending(
            PersonName.Create("Maria", "firstName"),
            PersonName.Create("Rossi", "lastName"),
            FiscalCode.Create("RSSMRA80A01F205Z"),
            VatNumber.Create("01234567890"),
            email,
            Now);

    [Fact]
    public void RegisterAsPending_CreatesUnconfirmedAccountWithoutPassword()
    {
        var user = Pending();

        Assert.False(user.EmailConfirmed);
        Assert.True(user.IsPendingActivation);
        Assert.Null(user.PasswordHash);
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(user.Id, user.OperatorId.Value);
        Assert.Equal(Now, user.RegisteredAt);
    }

    [Fact]
    public void RegisterAsPending_StoresPersonalDataAsValueObjects()
    {
        var user = Pending();

        Assert.Equal("Maria", user.FirstName.Value);
        Assert.Equal("Rossi", user.LastName.Value);
        Assert.Equal("RSSMRA80A01F205Z", user.FiscalCode.Value);
        Assert.Equal("01234567890", user.VatNumber.Value);
    }

    [Fact]
    public void RegisterAsPending_WhenEmailBlank_IsRejected()
    {
        var error = Assert.Throws<ValidationFailedException>(() => Pending(" "));

        Assert.Equal("email_required", error.ErrorCode);
        Assert.Equal("email", error.Field);
    }

    [Fact]
    public void Activate_ConfirmsEmailAndEndsPendingState()
    {
        var user = Pending();

        user.Activate();

        Assert.True(user.EmailConfirmed);
        Assert.False(user.IsPendingActivation);
    }

    [Fact]
    public void Activate_TwiceIsRejectedAsConflict()
    {
        var user = Pending();
        user.Activate();

        var error = Assert.Throws<ConflictException>(user.Activate);

        Assert.Equal("operator_already_active", error.ErrorCode);
    }
}
