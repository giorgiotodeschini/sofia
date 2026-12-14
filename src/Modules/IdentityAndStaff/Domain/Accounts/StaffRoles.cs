namespace IdentityAndStaff.Domain.Accounts;

/// <summary>Role names of the Identity &amp; Staff context (design D6).</summary>
public static class StaffRoles
{
    /// <summary>Every operator account holds this role.</summary>
    public const string Operator = "Operator";

    /// <summary>The Health Direction (administrator) authority. Never granted by registration or activation.</summary>
    public const string HealthDirector = "HealthDirector";

    public static readonly IReadOnlyList<string> All = [Operator, HealthDirector];
}
