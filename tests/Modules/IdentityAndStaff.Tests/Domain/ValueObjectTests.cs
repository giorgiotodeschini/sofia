using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Domain.ValueObjects;
using Xunit;

namespace IdentityAndStaff.Tests.Domain;

public sealed class ValueObjectTests
{
    [Fact]
    public void FiscalCode_IsNormalizedToUppercase()
    {
        var code = FiscalCode.Create("rssmra80a01f205z");

        Assert.Equal("RSSMRA80A01F205Z", code.Value);
    }

    [Fact]
    public void FiscalCode_TrimsSurroundingWhitespace()
    {
        Assert.Equal("RSSMRA80A01F205Z", FiscalCode.Create("  RSSMRA80A01F205Z \t").Value);
    }

    [Fact]
    public void FiscalCode_WithFifteenCharacters_IsRejected()
    {
        var error = Assert.Throws<ValidationFailedException>(() => FiscalCode.Create("RSSMRA80A01F205"));

        Assert.Equal("invalid_fiscal_code", error.ErrorCode);
        Assert.Equal("fiscalCode", error.Field);
    }

    [Fact]
    public void FiscalCode_WithWrongLayout_IsRejected()
    {
        // Digits where the surname letters belong.
        Assert.Throws<ValidationFailedException>(() => FiscalCode.Create("12345680A01F205Z"));
    }

    [Fact]
    public void FiscalCode_WhenBlank_IsRequired()
    {
        var error = Assert.Throws<ValidationFailedException>(() => FiscalCode.Create("   "));

        Assert.Equal("fiscal_code_required", error.ErrorCode);
    }

    [Fact]
    public void VatNumber_WithElevenDigits_IsAccepted()
    {
        Assert.Equal("01234567890", VatNumber.Create("01234567890").Value);
    }

    [Fact]
    public void VatNumber_WithCountryPrefix_IsRejected()
    {
        var error = Assert.Throws<ValidationFailedException>(() => VatNumber.Create("IT01234567890"));

        Assert.Equal("invalid_vat_number", error.ErrorCode);
        Assert.Equal("vatNumber", error.Field);
    }

    [Fact]
    public void VatNumber_WithTenDigits_IsRejected()
    {
        Assert.Throws<ValidationFailedException>(() => VatNumber.Create("0123456789"));
    }

    [Fact]
    public void VatNumber_WhenBlank_IsRequired()
    {
        var error = Assert.Throws<ValidationFailedException>(() => VatNumber.Create(null));

        Assert.Equal("vat_number_required", error.ErrorCode);
    }

    [Fact]
    public void PersonName_IsTrimmed()
    {
        Assert.Equal("Maria", PersonName.Create("  Maria ", "firstName").Value);
    }

    [Fact]
    public void PersonName_WhenWhitespaceOnly_IsRejectedWithFieldName()
    {
        var error = Assert.Throws<ValidationFailedException>(() => PersonName.Create("   ", "firstName"));

        Assert.Equal("name_required", error.ErrorCode);
        Assert.Equal("firstName", error.Field);
    }

    [Fact]
    public void PersonName_LongerThanMaximum_IsRejected()
    {
        var tooLong = new string('a', PersonName.MaximumLength + 1);

        Assert.Equal("name_too_long", Assert.Throws<ValidationFailedException>(() => PersonName.Create(tooLong, "lastName")).ErrorCode);
    }
}
