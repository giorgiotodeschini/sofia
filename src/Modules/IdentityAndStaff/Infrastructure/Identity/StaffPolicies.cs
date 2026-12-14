namespace IdentityAndStaff.Infrastructure.Identity;

/// <summary>Named authorization policies of the Identity &amp; Staff context.</summary>
public static class StaffPolicies
{
    /// <summary>Requires the HealthDirector role. Guards operator registration and qualification management.</summary>
    public const string HealthDirectorOnly = "HealthDirectorOnly";
}
