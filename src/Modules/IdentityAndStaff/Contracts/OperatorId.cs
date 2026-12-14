using IdentityAndStaff.Domain.Exceptions;

namespace IdentityAndStaff.Contracts;

/// <summary>Strongly-typed identifier of an operator account. Wraps the Identity user key.</summary>
public readonly record struct OperatorId
{
    public OperatorId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ValidationFailedException("invalid_operator_id", "Operator identifier must not be empty.", "operatorId");
        }

        Value = value;
    }

    public Guid Value { get; }

    /// <summary>Creates a new time-ordered identifier.</summary>
    public static OperatorId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
