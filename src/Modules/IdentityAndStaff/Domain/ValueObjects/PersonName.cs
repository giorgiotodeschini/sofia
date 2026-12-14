using IdentityAndStaff.Domain.Exceptions;

namespace IdentityAndStaff.Domain.ValueObjects;

/// <summary>A first or last name: non-blank after trimming, at most 100 characters.</summary>
public sealed record PersonName
{
    public const int MaximumLength = 100;

    private PersonName(string value) => Value = value;

    public string Value { get; }

    public static PersonName Create(string? raw, string field)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new ValidationFailedException("name_required", $"{field} is required.", field);
        }

        var trimmed = raw.Trim();
        if (trimmed.Length > MaximumLength)
        {
            throw new ValidationFailedException("name_too_long", $"{field} must be at most {MaximumLength} characters.", field);
        }

        return new PersonName(trimmed);
    }

    public override string ToString() => Value;
}
