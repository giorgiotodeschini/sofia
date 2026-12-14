using IdentityAndStaff.Features.RegisterOperator;
using Xunit;

namespace IdentityAndStaff.Tests.Features;

public sealed class RegisterOperatorValidatorTests
{
    private readonly RegisterOperatorValidator _validator = new();

    [Fact]
    public async Task CompleteCommand_IsValid()
    {
        var result = await _validator.ValidateAsync(Valid());

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task BlankFirstName_IsRejected(string? firstName)
    {
        var result = await _validator.ValidateAsync(Valid() with { FirstName = firstName });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterOperatorCommand.FirstName));
    }

    [Fact]
    public async Task MissingLastName_IsRejected()
    {
        var result = await _validator.ValidateAsync(Valid() with { LastName = null });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterOperatorCommand.LastName));
    }

    [Theory]
    [InlineData("RSSMRA80A01F205")]
    [InlineData("1234567890123456")]
    public async Task MalformedFiscalCode_IsRejected(string fiscalCode)
    {
        var result = await _validator.ValidateAsync(Valid() with { FiscalCode = fiscalCode });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterOperatorCommand.FiscalCode));
    }

    [Fact]
    public async Task LowercaseFiscalCode_IsAcceptedAndNormalizedByTheDomain()
    {
        var result = await _validator.ValidateAsync(Valid() with { FiscalCode = "rssmra80a01f205z" });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("IT01234567890")]
    [InlineData("0123456789")]
    public async Task MalformedVatNumber_IsRejected(string vatNumber)
    {
        var result = await _validator.ValidateAsync(Valid() with { VatNumber = vatNumber });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterOperatorCommand.VatNumber));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task InvalidEmail_IsRejected(string? email)
    {
        var result = await _validator.ValidateAsync(Valid() with { Email = email });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterOperatorCommand.Email));
    }

    [Fact]
    public async Task OperatorRole_IsAccepted()
    {
        var result = await _validator.ValidateAsync(Valid() with { Roles = ["Operator"] });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task HealthDirectorRole_IsRejected()
    {
        var result = await _validator.ValidateAsync(Valid() with { Roles = ["HealthDirector"] });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterOperatorCommand.Roles));
    }

    private static RegisterOperatorCommand Valid() =>
        new("Maria", "Rossi", "RSSMRA80A01F205Z", "01234567890", "maria.rossi@example.org", null);
}
