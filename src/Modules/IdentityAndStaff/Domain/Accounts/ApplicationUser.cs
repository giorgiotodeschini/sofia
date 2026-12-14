using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;

namespace IdentityAndStaff.Domain.Accounts;

/// <summary>
/// Operator account. Extends the Identity user with personal and fiscal data.
/// Activation is modelled through Identity's email-confirmation flag (design D2):
/// a pending account has <c>EmailConfirmed = false</c> and no password.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    // Parameterless constructor for EF Core materialization.
    protected ApplicationUser()
    {
    }

    public PersonName FirstName { get; private set; } = null!;

    public PersonName LastName { get; private set; } = null!;

    public FiscalCode FiscalCode { get; private set; } = null!;

    public VatNumber VatNumber { get; private set; } = null!;

    public DateTimeOffset RegisteredAt { get; private set; }

    public OperatorId OperatorId => new(Id);

    /// <summary>True when the operator has not yet completed the invitation flow.</summary>
    public bool IsPendingActivation => !EmailConfirmed;

    /// <summary>Creates an operator account awaiting activation through an invitation.</summary>
    public static ApplicationUser RegisterAsPending(
        PersonName firstName,
        PersonName lastName,
        FiscalCode fiscalCode,
        VatNumber vatNumber,
        string? email,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ValidationFailedException("email_required", "Email is required.", "email");
        }

        var normalizedEmail = email.Trim();
        return new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = false,
            FirstName = firstName,
            LastName = lastName,
            FiscalCode = fiscalCode,
            VatNumber = vatNumber,
            RegisteredAt = now,
        };
    }

    /// <summary>
    /// Marks the account active. Called only after the invitation is consumed and the initial
    /// password has been accepted. The email address is treated as verified by the invitation.
    /// </summary>
    public void Activate()
    {
        if (!IsPendingActivation)
        {
            throw new ConflictException("operator_already_active", "The operator account is already active.");
        }

        EmailConfirmed = true;
    }
}
