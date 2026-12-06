using Microsoft.AspNetCore.Identity;

namespace TrakX.Identity.Infrastructure.Persistence;

/// <summary>A role. Permissions are not linked to roles.</summary>
public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() { }
    public ApplicationRole(string name) : base(name) { }
}
