using System.Text.RegularExpressions;
using IdentityAndStaff.Domain.Exceptions;

namespace IdentityAndStaff.Domain.ValueObjects;

/// <summary>
/// Italian Codice Fiscale. Stored in uppercase. The check character is not verified (see design D9);
/// only the 16-character layout is enforced, including omocodia substitutions.
/// </summary>
public sealed partial record FiscalCode
{
    private const int Length = 16;

    private FiscalCode(string value) => Value = value;

    public string Value { get; }

    /// <summary>True when the raw value is a Codice Fiscale layout after trimming and uppercasing.</summary>
    public static bool IsWellFormed(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var normalized = raw.Trim().ToUpperInvariant();
        return normalized.Length == Length && Layout().IsMatch(normalized);
    }

    public static FiscalCode Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new ValidationFailedException("fiscal_code_required", "Fiscal code is required.", "fiscalCode");
        }

        if (!IsWellFormed(raw))
        {
            throw new ValidationFailedException(
                "invalid_fiscal_code",
                "Fiscal code must be 16 characters in the Codice Fiscale layout.",
                "fiscalCode");
        }

        return new FiscalCode(raw.Trim().ToUpperInvariant());
    }

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z]{6}[0-9LMNPQRSTUV]{2}[ABCDEHLMPRST][0-9LMNPQRSTUV]{2}[A-Z][0-9LMNPQRSTUV]{3}[A-Z]$")]
    private static partial Regex Layout();
}
