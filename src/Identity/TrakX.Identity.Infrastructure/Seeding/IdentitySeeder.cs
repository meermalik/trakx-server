using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using TrakX.Identity.Infrastructure.Persistence;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace TrakX.Identity.Infrastructure.Seeding;

public sealed class IdentitySeeder(
    IdentityDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles,
    IOpenIddictApplicationManager applications,
    IConfiguration configuration,
    ILogger<IdentitySeeder> logger)
{
    public const string MobileClientId = "trakx-mobile";

    public async Task MigrateAndSeedAsync(CancellationToken ct)
    {
        await db.Database.MigrateAsync(ct);
        await EnsureMobileClientAsync(ct);
        await EnsureRolesAsync();
        await EnsureAdminAsync();
    }

    // Public client: the mobile/web apps cannot keep a secret. Password + refresh flows only.
    private async Task EnsureMobileClientAsync(CancellationToken ct)
    {
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = MobileClientId,
            ClientType = ClientTypes.Public,
            DisplayName = "TrakX mobile and web clients",
            Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Revocation,
                Permissions.GrantTypes.Password,
                Permissions.GrantTypes.RefreshToken,
                Permissions.Scopes.Email,
                Permissions.Scopes.Roles,
                Permissions.Prefixes.Scope + Scopes.OfflineAccess
            }
        };

        if (await applications.FindByClientIdAsync(MobileClientId, ct) is { } existing)
        {
            await applications.UpdateAsync(existing, descriptor, ct);
            return;
        }

        await applications.CreateAsync(descriptor, ct);
        logger.LogInformation("Registered OpenIddict client {ClientId}", MobileClientId);
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var name in RoleCatalog.Roles)
            if (await roles.FindByNameAsync(name) is null)
                Require(await roles.CreateAsync(new ApplicationRole(name) { Id = Guid.NewGuid() }), $"creating role {name}");
    }

    private static void Require(IdentityResult result, string action)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Seeding failed {action}: " + string.Join("; ", result.Errors.Select(e => e.Code)));
    }

    private async Task EnsureAdminAsync()
    {
        var email = configuration["Identity:Seed:AdminEmail"];
        var password = configuration["Identity:Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true };
            Require(await users.CreateAsync(user, password), "creating admin");
            logger.LogInformation("Seeded initial user {Email}", email);
        }

        if (!await users.IsInRoleAsync(user, RoleCatalog.EndUser))
            Require(await users.AddToRoleAsync(user, RoleCatalog.EndUser), "assigning admin role");
    }
}
