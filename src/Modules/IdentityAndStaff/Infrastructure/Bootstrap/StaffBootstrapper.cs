using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.ValueObjects;
using IdentityAndStaff.Infrastructure.Invitations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IdentityAndStaff.Infrastructure.Bootstrap;

/// <summary>Creates the staff roles and, when none exists, the first Health Direction account. Idempotent.</summary>
internal sealed class StaffBootstrapper(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager,
    OperatorInvitationIssuer invitationIssuer,
    TimeProvider timeProvider,
    IOptions<BootstrapOptions> options)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await EnsureRolesAsync();

        var seed = options.Value;
        if (string.IsNullOrWhiteSpace(seed.HealthDirectorEmail))
        {
            return;
        }

        if ((await userManager.GetUsersInRoleAsync(StaffRoles.HealthDirector)).Count > 0)
        {
            return;
        }

        var user = ApplicationUser.RegisterAsPending(
            PersonName.Create(seed.FirstName, "firstName"),
            PersonName.Create(seed.LastName, "lastName"),
            FiscalCode.Create(seed.FiscalCode),
            VatNumber.Create(seed.VatNumber),
            seed.HealthDirectorEmail,
            timeProvider.GetUtcNow());

        await EnsureSucceededAsync(await userManager.CreateAsync(user), "create the Health Direction account");
        await EnsureSucceededAsync(await userManager.AddToRoleAsync(user, StaffRoles.HealthDirector), "assign the HealthDirector role");

        await invitationIssuer.IssueAsync(user, cancellationToken);
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var role in StaffRoles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            await EnsureSucceededAsync(
                await roleManager.CreateAsync(new IdentityRole<Guid> { Id = Guid.CreateVersion7(), Name = role }),
                $"create the {role} role");
        }
    }

    private static Task EnsureSucceededAsync(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var reasons = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Bootstrap could not {action}: {reasons}");
        }

        return Task.CompletedTask;
    }
}
