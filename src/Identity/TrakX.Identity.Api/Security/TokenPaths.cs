namespace TrakX.Identity.Api.Security;

internal static class TokenPaths
{
    private static readonly string[] Paths = ["/connect/token", "/connect/revoke"];

    /// <summary>Matches ignoring case and trailing slashes, so "/connect/token/" can't slip past the throttle.</summary>
    public static bool IsTokenOrRevoke(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        && Paths.Any(p => request.Path.Value?.TrimEnd('/').Equals(p, StringComparison.OrdinalIgnoreCase) == true);
}
