using Microsoft.Extensions.Options;

namespace IdentityAndStaff.Infrastructure.Bootstrap;

/// <summary>
/// Seed for the first Health Direction account (configuration section <c>Bootstrap</c>, design D6).
/// The account is created only when no HealthDirector exists, then activated through a normal invitation.
/// </summary>
public sealed class BootstrapOptions
{
    public const string SectionName = "Bootstrap";

    public string HealthDirectorEmail { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string FiscalCode { get; set; } = string.Empty;

    public string VatNumber { get; set; } = string.Empty;
}

/// <summary>When a HealthDirector email is configured, the rest of the profile must be configured too.</summary>
public sealed class BootstrapOptionsValidator : IValidateOptions<BootstrapOptions>
{
    public ValidateOptionsResult Validate(string? name, BootstrapOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.HealthDirectorEmail))
        {
            return ValidateOptionsResult.Success;
        }

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(options.FirstName)) missing.Add("Bootstrap:FirstName");
        if (string.IsNullOrWhiteSpace(options.LastName)) missing.Add("Bootstrap:LastName");
        if (string.IsNullOrWhiteSpace(options.FiscalCode)) missing.Add("Bootstrap:FiscalCode");
        if (string.IsNullOrWhiteSpace(options.VatNumber)) missing.Add("Bootstrap:VatNumber");

        return missing.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Bootstrap:HealthDirectorEmail is set but these keys are missing: {string.Join(", ", missing)}.");
    }
}
