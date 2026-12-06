using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.Extensions.Options;

namespace TrakX.Identity.Api.Compatibility;

public sealed class LegacyAuthOptions
{
    // Cookie names and flags are NOT confirmed against the current system (see docs/open-questions.md).
    public string AccessTokenCookie { get; set; } = "access_token";
    public string RefreshTokenCookie { get; set; } = "refresh_token";
    public bool SecureCookies { get; set; } = true;
    public string ClientId { get; set; } = "trakx-mobile";
}

/// <summary>
/// Serves the existing Mobile API contract (<c>POST /mobile/auth/login|refresh|logout</c>) by translating it onto the
/// standard OpenIddict endpoints, so the existing Flutter clients keep working. Must run before UseAuthentication.
/// </summary>
public sealed class LegacyAuthMiddleware(RequestDelegate next, IOptions<LegacyAuthOptions> options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly LegacyAuthOptions _options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method) ||
            !context.Request.Path.StartsWithSegments("/mobile/auth", StringComparison.OrdinalIgnoreCase, out var rest))
        {
            await next(context);
            return;
        }

        switch (rest.Value?.ToLowerInvariant())
        {
            case "/login": await LoginAsync(context); break;
            case "/refresh": await RefreshAsync(context); break;
            case "/logout": await LogoutAsync(context); break;
            default: await next(context); break;
        }
    }

    private async Task LoginAsync(HttpContext context)
    {
        LoginRequest? login;
        try { login = await context.Request.ReadFromJsonAsync<LoginRequest>(Json, context.RequestAborted); }
        catch (JsonException) { login = null; }

        if (login is null || string.IsNullOrEmpty(login.Username) || string.IsNullOrEmpty(login.Password))
        {
            await WriteEnvelopeAsync(context, StatusCodes.Status400BadRequest, false, "Username and password are required.", null);
            return;
        }

        var result = await ForwardAsync(context, "/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = _options.ClientId,
            ["username"] = login.Username,
            ["password"] = login.Password,
            ["scope"] = "offline_access"
        });
        await CompleteTokenResponseAsync(context, result);
    }

    private async Task RefreshAsync(HttpContext context)
    {
        if (!context.Request.Cookies.TryGetValue(_options.RefreshTokenCookie, out var refreshToken) || string.IsNullOrEmpty(refreshToken))
        {
            await WriteEnvelopeAsync(context, StatusCodes.Status401Unauthorized, false, "Refresh token is missing.", null);
            return;
        }

        var result = await ForwardAsync(context, "/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = _options.ClientId,
            ["refresh_token"] = refreshToken
        });
        await CompleteTokenResponseAsync(context, result);
    }

    private async Task LogoutAsync(HttpContext context)
    {
        if (context.Request.Cookies.TryGetValue(_options.RefreshTokenCookie, out var refreshToken) && !string.IsNullOrEmpty(refreshToken))
        {
            await ForwardAsync(context, "/connect/revoke", new Dictionary<string, string>
            {
                ["client_id"] = _options.ClientId,
                ["token"] = refreshToken,
                ["token_type_hint"] = "refresh_token"
            });
        }

        ClearCookies(context);
        await WriteEnvelopeAsync(context, StatusCodes.Status200OK, true, "Logged out successfully.", new AuthData(null, null, null, null));
    }

    private async Task CompleteTokenResponseAsync(HttpContext context, (int Status, string Body) result)
    {
        using var doc = JsonDocument.Parse(result.Body);
        var root = doc.RootElement;

        if (result.Status != StatusCodes.Status200OK)
        {
            ClearCookies(context);
            var description = root.TryGetProperty("error_description", out var d) ? d.GetString() : "Authentication failed.";
            await WriteEnvelopeAsync(context, StatusCodes.Status401Unauthorized, false, description ?? "Authentication failed.", null);
            return;
        }

        var accessToken = root.GetProperty("access_token").GetString()!;
        var refreshToken = root.GetProperty("refresh_token").GetString()!;
        var configuration = context.RequestServices.GetRequiredService<IConfiguration>();
        // Use the configured lifetime, not the response's seconds-remaining (which can read 899 s), so the value is a clean duration.
        var expiresIn = TimeSpan.FromMinutes(configuration.GetValue("Identity:Tokens:AccessTokenMinutes", 15));
        var refreshLifetime = TimeSpan.FromDays(configuration.GetValue("Identity:Tokens:RefreshTokenDays", 30));

        context.Response.Cookies.Append(_options.AccessTokenCookie, accessToken, CookieFor(context, "/", expiresIn));
        context.Response.Cookies.Append(_options.RefreshTokenCookie, refreshToken, CookieFor(context, "/mobile/auth", refreshLifetime));

        // expiresIn is an ISO-8601 duration (e.g. PT15M); refreshTokenExpiresIn is whole days as text. Both per the OpenAPI examples.
        await WriteEnvelopeAsync(context, StatusCodes.Status200OK, true, "Success",
            new AuthData(accessToken, refreshToken, XmlConvert.ToString(expiresIn), ((int)refreshLifetime.TotalDays).ToString()));
    }

    private CookieOptions CookieFor(HttpContext context, string path, TimeSpan lifetime) => new()
    {
        HttpOnly = true,
        Secure = _options.SecureCookies,
        SameSite = SameSiteMode.Lax,
        Path = path,
        MaxAge = lifetime
    };

    private void ClearCookies(HttpContext context)
    {
        context.Response.Cookies.Delete(_options.AccessTokenCookie, new CookieOptions { Path = "/" });
        context.Response.Cookies.Delete(_options.RefreshTokenCookie, new CookieOptions { Path = "/mobile/auth" });
    }

    /// <summary>Rewrites the request onto an OpenIddict endpoint, runs the rest of the pipeline and captures its response.</summary>
    private async Task<(int Status, string Body)> ForwardAsync(HttpContext context, string path, Dictionary<string, string> form)
    {
        var payload = await new FormUrlEncodedContent(form).ReadAsByteArrayAsync(context.RequestAborted);
        context.Request.Path = path;
        context.Request.ContentType = "application/x-www-form-urlencoded";
        context.Request.ContentLength = payload.Length;
        context.Request.Body = new MemoryStream(payload);

        var original = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        var status = context.Response.StatusCode;
        var body = Encoding.UTF8.GetString(buffer.ToArray());
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = null;
        context.Response.ContentLength = null; // Kestrel rejects a body that doesn't match the forwarded length
        context.Response.Headers.Remove("Cache-Control");
        context.Response.Headers.Remove("Pragma");
        if (string.IsNullOrWhiteSpace(body)) body = "{}";
        return (status, body);
    }

    private static Task WriteEnvelopeAsync(HttpContext context, int status, bool success, string message, AuthData? data)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new
        {
            success,
            message,
            data,
            errors = success ? Array.Empty<string>() : new[] { message },
            meta = (object?)null
        }, Json);
    }

    private sealed record LoginRequest(string? Username, string? Password, bool? RememberMe);

    private sealed record AuthData(string? AccessToken, string? RefreshToken, string? ExpiresIn, string? RefreshTokenExpiresIn);
}
