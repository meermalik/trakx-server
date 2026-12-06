namespace TrakX.Identity.Infrastructure.Seeding;

/// <summary>Roles seeded on startup. Permissions are deliberately not linked to roles; they will come from separate logic.</summary>
public static class RoleCatalog
{
    public const string EndUser = "END USER";

    public static readonly IReadOnlyList<string> Roles = [EndUser];
}
