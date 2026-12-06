using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace TrakX.Identity.Api.Security;

/// <summary>
/// Lets clients send grant_type, client_id and scope as X-Grant-Type, X-Client-Id and X-Scope headers. They are merged into the
/// form body before OpenIddict runs, which only reads RFC 6749 form parameters. A value already in the body wins.
/// </summary>
public sealed class HeaderParametersMiddleware(RequestDelegate next)
{
    private static readonly (string Header, string Parameter)[] Map =
    [
        ("X-Grant-Type", "grant_type"),
        ("X-Client-Id", "client_id"),
        ("X-Scope", "scope"),
    ];

    private static readonly string[] Paths = ["/connect/token", "/connect/revoke"];

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if (!HttpMethods.IsPost(request.Method)
            || !Paths.Any(p => request.Path.Equals(p, StringComparison.OrdinalIgnoreCase))
            || !Map.Any(m => request.Headers.ContainsKey(m.Header)))
        {
            await next(context);
            return;
        }

        var fields = new List<KeyValuePair<string, string?>>();
        if (request.HasFormContentType)
        {
            foreach (var (key, values) in await request.ReadFormAsync(context.RequestAborted))
                foreach (var value in values)
                    fields.Add(new(key, value));
        }

        foreach (var (header, parameter) in Map)
        {
            if (request.Headers.TryGetValue(header, out var value) && value.Count > 0
                && !fields.Any(f => f.Key == parameter))
                fields.Add(new(parameter, value.ToString()));
        }

        var body = Encoding.UTF8.GetBytes(string.Join('&',
            fields.Select(f => $"{Uri.EscapeDataString(f.Key)}={Uri.EscapeDataString(f.Value ?? string.Empty)}")));
        request.Body = new MemoryStream(body);
        request.ContentType = "application/x-www-form-urlencoded";
        request.ContentLength = body.Length;
        // Drop the cached form so downstream readers parse the merged body.
        context.Features.Set<Microsoft.AspNetCore.Http.Features.IFormFeature>(null);

        await next(context);
    }
}
