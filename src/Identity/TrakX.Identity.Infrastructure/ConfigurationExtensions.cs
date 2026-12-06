using Microsoft.Extensions.Configuration;

namespace TrakX.Identity.Infrastructure;

public static class ConfigurationExtensions
{
    /// <summary>Reads a setting that must come from configuration (appsettings*.json, env vars); there is no in-code default.</summary>
    public static T GetRequired<T>(this IConfiguration configuration, string key) where T : struct =>
        configuration.GetSection(key).Get<T?>()
            ?? throw new InvalidOperationException($"Configuration value '{key}' is required.");
}
