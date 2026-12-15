using Microsoft.Extensions.Options;

namespace IdentityAndStaff.Infrastructure.Persistence;

/// <summary>
/// The <c>ConnectionStrings</c> section, bound at startup so that a missing staff connection string stops the host
/// before it serves requests. The property name must match <see cref="IdentityAndStaffModule.ConnectionStringName"/>.
/// </summary>
public sealed class StaffConnectionStringOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>Value of <c>ConnectionStrings:Sofia</c>.</summary>
    public string? Sofia { get; set; }
}

/// <summary>Rejects startup when the staff connection string is missing or blank.</summary>
public sealed class StaffConnectionStringOptionsValidator : IValidateOptions<StaffConnectionStringOptions>
{
    public ValidateOptionsResult Validate(string? name, StaffConnectionStringOptions options) =>
        string.IsNullOrWhiteSpace(options.Sofia)
            ? ValidateOptionsResult.Fail($"ConnectionStrings:{IdentityAndStaffModule.ConnectionStringName} is not configured.")
            : ValidateOptionsResult.Success;
}
