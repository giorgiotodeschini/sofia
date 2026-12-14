using IdentityAndStaff.Domain.Accounts;
using Microsoft.AspNetCore.Identity;

namespace IdentityAndStaff.Infrastructure.Identity;

/// <summary>
/// Password rules that Identity's built-in validator does not provide: a maximum length of 128
/// characters and no password that contains the account's email address (case-insensitive).
/// The character-class and minimum-length rules come from <see cref="PasswordOptions"/>.
/// </summary>
public sealed class EmailAndLengthPasswordValidator : IPasswordValidator<ApplicationUser>
{
    public const int MaximumLength = 128;

    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        if (password is null)
        {
            // Missing passwords are reported by the built-in validator.
            return Task.FromResult(IdentityResult.Success);
        }

        var errors = new List<IdentityError>();

        if (password.Length > MaximumLength)
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordTooLong",
                Description = $"Passwords must be at most {MaximumLength} characters.",
            });
        }

        var email = user.Email;
        if (!string.IsNullOrEmpty(email) && password.Contains(email, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordContainsEmail",
                Description = "Passwords must not contain the account email address.",
            });
        }

        return Task.FromResult(errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed([.. errors]));
    }
}
