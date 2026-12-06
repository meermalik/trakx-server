using Microsoft.AspNetCore.Identity;

namespace TrakX.Identity.Infrastructure.Persistence;

/// <summary>Persistence model for a login account. Authorization data (company, vehicles) lives in the Platform.</summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>Shown to people (token `name` claim); the login name stays in UserName.</summary>
    public string? DisplayName { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
