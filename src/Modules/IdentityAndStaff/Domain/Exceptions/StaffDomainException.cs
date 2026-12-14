namespace IdentityAndStaff.Domain.Exceptions;

/// <summary>
/// Base type for every rule violation raised by the Identity &amp; Staff domain.
/// Each subclass corresponds to one HTTP error category, so the API layer can map
/// it without inspecting messages.
/// </summary>
public abstract class StaffDomainException(string errorCode, string message) : Exception(message)
{
    /// <summary>Stable, machine-readable error code (snake_case).</summary>
    public string ErrorCode { get; } = errorCode;
}

/// <summary>A value or request violates a validation rule (maps to 400).</summary>
public sealed class ValidationFailedException(
    string errorCode,
    string message,
    string? field = null,
    IReadOnlyDictionary<string, string[]>? errors = null)
    : StaffDomainException(errorCode, message)
{
    /// <summary>The offending field name, when the violation is tied to one field.</summary>
    public string? Field { get; } = field;

    /// <summary>Every field error keyed by camelCase field name. Empty when no field detail is available.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; } =
        errors ?? (field is null
            ? new Dictionary<string, string[]>()
            : new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>The request conflicts with existing state, such as a duplicate (maps to 409).</summary>
public sealed class ConflictException(string errorCode, string message)
    : StaffDomainException(errorCode, message);

/// <summary>The referenced entity does not exist or is not in a usable state (maps to 404).</summary>
public sealed class NotFoundException(string errorCode, string message)
    : StaffDomainException(errorCode, message);

/// <summary>The caller is authenticated but lacks the required role (maps to 403).</summary>
public sealed class ForbiddenException(string errorCode, string message)
    : StaffDomainException(errorCode, message);
