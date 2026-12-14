using IdentityAndStaff.Domain.Invitations;
using Microsoft.Extensions.Options;

namespace IdentityAndStaff.Infrastructure.Configuration;

/// <summary>Settings for operator activation invitations (configuration section <c>Invitations</c>).</summary>
public sealed class InvitationOptions
{
    public const string SectionName = "Invitations";

    /// <summary>Validity of an invitation. Must be greater than zero and at most 48 hours.</summary>
    public TimeSpan Lifetime { get; set; } = OperatorInvitation.MaximumLifetime;

    /// <summary>Base URL of the activation page. The invitation token is appended as <c>?token=</c>.</summary>
    public string ActivationBaseUrl { get; set; } = "http://localhost:4200/activate";
}

/// <summary>Rejects invitation settings that violate the 48-hour ceiling (design D3).</summary>
public sealed class InvitationOptionsValidator : IValidateOptions<InvitationOptions>
{
    public ValidateOptionsResult Validate(string? name, InvitationOptions options)
    {
        var failures = new List<string>();

        if (options.Lifetime <= TimeSpan.Zero || options.Lifetime > OperatorInvitation.MaximumLifetime)
        {
            failures.Add(
                $"Invitations:Lifetime must be greater than zero and at most {OperatorInvitation.MaximumLifetime.TotalHours} hours; " +
                $"configured value is {options.Lifetime}. Use the d.hh:mm:ss format, for example 2.00:00:00 for 48 hours " +
                "(\"48:00:00\" is read as 48 days).");
        }

        if (!Uri.TryCreate(options.ActivationBaseUrl, UriKind.Absolute, out _))
        {
            failures.Add("Invitations:ActivationBaseUrl must be an absolute URL.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
