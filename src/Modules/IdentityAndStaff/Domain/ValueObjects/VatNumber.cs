using System.Text.RegularExpressions;
using IdentityAndStaff.Domain.Exceptions;

namespace IdentityAndStaff.Domain.ValueObjects;

/// <summary>Italian Partita IVA: exactly 11 digits. The check digit is not verified (see design D9).</summary>
public sealed partial record VatNumber
{
    private VatNumber(string value) => Value = value;

    public string Value { get; }

    /// <summary>True when the raw value is exactly 11 digits after trimming.</summary>
    public static bool IsWellFormed(string? raw) =>
        !string.IsNullOrWhiteSpace(raw) && Digits().IsMatch(raw.Trim());

    public static VatNumber Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new ValidationFailedException("vat_number_required", "VAT number is required.", "vatNumber");
        }

        if (!IsWellFormed(raw))
        {
            throw new ValidationFailedException("invalid_vat_number", "VAT number must be exactly 11 digits.", "vatNumber");
        }

        return new VatNumber(raw.Trim());
    }

    public override string ToString() => Value;

    [GeneratedRegex("^[0-9]{11}$")]
    private static partial Regex Digits();
}
