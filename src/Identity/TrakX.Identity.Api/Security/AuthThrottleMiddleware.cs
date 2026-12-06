using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace TrakX.Identity.Api.Security;

public sealed class AuthThrottleOptions
{
    /// <summary>Requests per client IP to /connect/token and /connect/revoke within <see cref="IpWindowSeconds"/>.</summary>
    [Range(1, int.MaxValue)] public int IpPermitLimit { get; set; }
    [Range(1, int.MaxValue)] public int IpWindowSeconds { get; set; }

    /// <summary>Password attempts per username and IP within <see cref="UsernameWindowSeconds"/>.</summary>
    [Range(1, int.MaxValue)] public int UsernamePermitLimit { get; set; }
    [Range(1, int.MaxValue)] public int UsernameWindowSeconds { get; set; }
}

/// <summary>
/// Throttles the token and revocation endpoints before OpenIddict handles them: per client IP for every request, and
/// additionally per username for password grants. Complements per-account lockout, which only counts failures on known accounts.
/// </summary>
public sealed class AuthThrottleMiddleware : IDisposable
{
    private readonly RequestDelegate _next;
    private readonly PartitionedRateLimiter<string> _byIp;
    private readonly PartitionedRateLimiter<string> _byUsername;
    private readonly TimeSpan _ipWindow;
    private readonly TimeSpan _usernameWindow;

    public AuthThrottleMiddleware(RequestDelegate next, IOptions<AuthThrottleOptions> options)
    {
        _next = next;
        var o = options.Value;
        _ipWindow = TimeSpan.FromSeconds(o.IpWindowSeconds);
        _usernameWindow = TimeSpan.FromSeconds(o.UsernameWindowSeconds);
        _byIp = Create(o.IpPermitLimit, _ipWindow);
        _byUsername = Create(o.UsernamePermitLimit, _usernameWindow);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!TokenPaths.IsTokenOrRevoke(context.Request))
        {
            await _next(context);
            return;
        }

        using var ipLease = await _byIp.AcquireAsync(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", 1, context.RequestAborted);
        if (!ipLease.IsAcquired)
        {
            await RejectAsync(context, ipLease, _ipWindow);
            return;
        }

        if (context.Request.HasFormContentType)
        {
            // The parsed form is cached on the request, so OpenIddict can read it again afterwards.
            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            if (form["grant_type"] == "password" && form["username"].ToString() is { Length: > 0 } username)
            {
                // Keyed by username and IP so a stranger can't exhaust a victim's budget from elsewhere; guessing across
                // many IPs is still bounded by account lockout.
                var name = username.Trim().ToLowerInvariant();
                var key = (name.Length > 256 ? name[..256] : name) + "|" + context.Connection.RemoteIpAddress;
                using var userLease = await _byUsername.AcquireAsync(key, 1, context.RequestAborted);
                if (!userLease.IsAcquired)
                {
                    await RejectAsync(context, userLease, _usernameWindow);
                    return;
                }
            }
        }

        await _next(context);
    }

    private static PartitionedRateLimiter<string> Create(int permits, TimeSpan window) =>
        PartitionedRateLimiter.Create<string, string>(key =>
            RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                SegmentsPerWindow = 6,
                QueueLimit = 0
            }));

    private static Task RejectAsync(HttpContext context, RateLimitLease lease, TimeSpan window)
    {
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        // Sliding-window leases carry no retry hint; the full window is a safe upper bound.
        var retryAfter = lease.TryGetMetadata(MetadataName.RetryAfter, out var hint) ? hint : window;
        context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        return context.Response.WriteAsJsonAsync(new
        {
            error = "too_many_requests",
            error_description = "Too many attempts. Try again later."
        });
    }

    public void Dispose()
    {
        _byIp.Dispose();
        _byUsername.Dispose();
    }
}
