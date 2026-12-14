using System.Net.Http.Headers;
using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityAndStaff.IntegrationTests.Hosting;

/// <summary>Creates accounts and HTTP clients that carry a real Identity session cookie.</summary>
internal static class SignedInClient
{
    public const string Password = "Correct-Horse-42!";

    /// <summary>Creates an active account with the given role (the bootstrap has already created the roles on host start).</summary>
    public static async Task<ApplicationUser> CreateActiveUserAsync(
        WebApplicationFactory<Program> factory,
        string email,
        string role,
        int number)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = StaffTestData.PendingUser(email, StaffTestData.FiscalCodeFor(number), StaffTestData.VatNumberFor(number));
        user.Activate();

        var created = await users.CreateAsync(user, Password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", created.Errors.Select(error => error.Code)));
        }

        var roleAssigned = await users.AddToRoleAsync(user, role);
        if (!roleAssigned.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", roleAssigned.Errors.Select(error => error.Code)));
        }

        return user;
    }

    /// <summary>Returns a client whose requests carry the session cookie issued for <paramref name="email"/>.</summary>
    public static async Task<HttpClient> ForAsync(WebApplicationFactory<Program> factory, string email)
    {
        using var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });
        var response = await anonymous.PostAsync($"{StaffWebApplicationFactory.TestSignInPath}?email={Uri.EscapeDataString(email)}", content: null);
        response.EnsureSuccessStatusCode();

        var sessionCookie = response.Headers.GetValues("Set-Cookie")
            .Select(cookie => cookie.Split(';')[0])
            .Single(cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
        return client;
    }
}
