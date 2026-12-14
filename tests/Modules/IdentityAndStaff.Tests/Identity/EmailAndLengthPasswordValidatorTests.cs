using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.ValueObjects;
using IdentityAndStaff.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace IdentityAndStaff.Tests.Identity;

public sealed class EmailAndLengthPasswordValidatorTests
{
    private const string Email = "maria.rossi@example.org";

    private static readonly ApplicationUser User = ApplicationUser.RegisterAsPending(
        PersonName.Create("Maria", "firstName"),
        PersonName.Create("Rossi", "lastName"),
        FiscalCode.Create("RSSMRA80A01F205Z"),
        VatNumber.Create("01234567890"),
        Email,
        DateTimeOffset.UnixEpoch);

    private readonly EmailAndLengthPasswordValidator _validator = new();

    [Fact]
    public async Task PasswordOfMaximumLength_IsAccepted()
    {
        var password = "Aa1!" + new string('x', EmailAndLengthPasswordValidator.MaximumLength - 4);

        var result = await Validate(password);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task PasswordOneCharacterOverMaximum_IsRejected()
    {
        var password = "Aa1!" + new string('x', EmailAndLengthPasswordValidator.MaximumLength - 3);

        var result = await Validate(password);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Code == "PasswordTooLong");
    }

    [Fact]
    public async Task PasswordContainingEmail_IsRejectedRegardlessOfCase()
    {
        var result = await Validate("Prefix-MARIA.ROSSI@example.org-suffix1!");

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Code == "PasswordContainsEmail");
    }

    [Fact]
    public async Task PasswordWithoutEmail_PassesThisValidator()
    {
        var result = await Validate("Correct-Horse-Battery-42");

        Assert.True(result.Succeeded);
    }

    private async Task<IdentityResult> Validate(string password) =>
        await _validator.ValidateAsync(null!, User, password);
}
