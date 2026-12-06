using Microsoft.AspNetCore.Identity;

namespace TrakX.Identity.Infrastructure.Persistence;

/// <summary>Persistence model for a login account. Authorization data (company, vehicles, roles) lives in the Platform.</summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
