using IdentityAndStaff.Domain.Exceptions;

namespace IdentityAndStaff.Contracts;

/// <summary>Strongly-typed identifier of an operational service.</summary>
public readonly record struct ServiceId
{
    public ServiceId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ValidationFailedException("invalid_service_id", "Service identifier must not be empty.", "serviceId");
        }

        Value = value;
    }

    public Guid Value { get; }

    /// <summary>Creates a new time-ordered identifier.</summary>
    public static ServiceId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
