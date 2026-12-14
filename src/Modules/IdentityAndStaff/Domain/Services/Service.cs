using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;

namespace IdentityAndStaff.Domain.Services;

/// <summary>
/// Operational service as referenced by the Identity &amp; Staff context (design D10).
/// Scheduling configuration belongs to ShiftManagement.
/// </summary>
public sealed class Service
{
    public const int MaximumNameLength = 100;

    // Parameterless constructor for EF Core materialization.
    private Service()
    {
    }

    public ServiceId Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Lowercase form of <see cref="Name"/>, used for the case-insensitive uniqueness index.</summary>
    public string NormalizedName { get; private set; } = string.Empty;

    public static Service Register(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationFailedException("service_name_required", "Service name is required.", "name");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > MaximumNameLength)
        {
            throw new ValidationFailedException(
                "service_name_too_long",
                $"Service name must be at most {MaximumNameLength} characters.",
                "name");
        }

        return new Service { Id = ServiceId.New(), Name = trimmed, NormalizedName = trimmed.ToLowerInvariant() };
    }
}
