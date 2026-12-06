using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using TrakX.Identity.Api.Compatibility;
using TrakX.Identity.Infrastructure;
using TrakX.Identity.Infrastructure.Persistence;
using TrakX.Identity.Infrastructure.Seeding;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.Configure<LegacyAuthOptions>(builder.Configuration.GetSection("Identity:LegacyAuth"));
builder.Services.PostConfigure<LegacyAuthOptions>(o =>
{
    if (builder.Configuration["Identity:LegacyAuth:SecureCookies"] is null)
        o.SecureCookies = !builder.Environment.IsDevelopment();
});

var tokenOptions = builder.Configuration.GetSection("Identity:Tokens");
builder.Services.AddOpenIddict()
    .AddServer(server =>
    {
        server.SetTokenEndpointUris("/connect/token");
        server.SetRevocationEndpointUris("/connect/revoke");
        server.AllowPasswordFlow().AllowRefreshTokenFlow();
        server.RegisterScopes(Scopes.Email, Scopes.Roles, Scopes.OfflineAccess);

        server.SetAccessTokenLifetime(TimeSpan.FromMinutes(tokenOptions.GetValue("AccessTokenMinutes", 15)));
        server.SetRefreshTokenLifetime(TimeSpan.FromDays(tokenOptions.GetValue("RefreshTokenDays", 30)));

        if (builder.Configuration["Identity:Issuer"] is { Length: > 0 } issuer)
            server.SetIssuer(new Uri(issuer));

        // Signed (not encrypted) JWTs so the Platform can validate them from the public JWKS with no call to Identity.
        server.DisableAccessTokenEncryption();

        if (builder.Environment.IsDevelopment())
        {
            // Dev only: keys are regenerated on each start, so previously issued tokens become invalid.
            server.AddEphemeralEncryptionKey().AddEphemeralSigningKey();
        }
        else
        {
            var signing = builder.Configuration["Identity:SigningCertificatePath"]
                ?? throw new InvalidOperationException("Identity:SigningCertificatePath is required outside Development.");
            var encryption = builder.Configuration["Identity:EncryptionCertificatePath"]
                ?? throw new InvalidOperationException("Identity:EncryptionCertificatePath is required outside Development.");
            server.AddSigningCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                signing, builder.Configuration["Identity:SigningCertificatePassword"]));
            server.AddEncryptionCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                encryption, builder.Configuration["Identity:EncryptionCertificatePassword"]));
        }

        server.UseAspNetCore()
            .EnableTokenEndpointPassthrough()
            .DisableTransportSecurityRequirement(); // TLS is terminated by the reverse proxy / host.
    });

var app = builder.Build();

if (app.Configuration.GetValue("Identity:ApplyMigrationsOnStartup", app.Environment.IsDevelopment()))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().MigrateAndSeedAsync(CancellationToken.None);
}

app.UseMiddleware<LegacyAuthMiddleware>();
app.UseRouting(); // explicit so routing happens after the legacy path rewrite
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapPost("/connect/token", HandleTokenAsync);

app.Run();

static async Task<IResult> HandleTokenAsync(HttpContext context, UserManager<ApplicationUser> users)
{
    var request = context.GetOpenIddictServerRequest()
        ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

    if (request.IsPasswordGrantType())
    {
        var user = await users.FindByNameAsync(request.Username!) ?? await users.FindByEmailAsync(request.Username!);
        if (user is null)
            return Rejected(Errors.InvalidGrant, "The username or password is invalid.");

        if (await users.IsLockedOutAsync(user))
            return Rejected(Errors.InvalidGrant, "The account is temporarily locked.");

        if (!await users.CheckPasswordAsync(user, request.Password!))
        {
            await users.AccessFailedAsync(user);
            return Rejected(Errors.InvalidGrant, "The username or password is invalid.");
        }

        await users.ResetAccessFailedCountAsync(user);
        return Results.SignIn(BuildPrincipal(user, request.GetScopes()), authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    if (request.IsRefreshTokenGrantType())
    {
        var result = await context.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var user = result.Principal is null ? null : await users.FindByIdAsync(result.Principal.GetClaim(Claims.Subject)!);
        if (user is null || await users.IsLockedOutAsync(user))
            return Rejected(Errors.InvalidGrant, "The refresh token is no longer valid.");

        return Results.SignIn(BuildPrincipal(user, result.Principal!.GetScopes()), authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    throw new InvalidOperationException("The specified grant type is not supported.");
}

static ClaimsPrincipal BuildPrincipal(ApplicationUser user, IEnumerable<string> scopes)
{
    var identity = new ClaimsIdentity(
        authenticationType: "OpenIddict.Server.AspNetCore", nameType: Claims.Name, roleType: Claims.Role);
    identity.SetClaim(Claims.Subject, user.Id.ToString())
        .SetClaim(Claims.Name, user.UserName)
        .SetClaim(Claims.Email, user.Email);

    var principal = new ClaimsPrincipal(identity);
    principal.SetScopes(scopes);
    // Claims go into the access token only; no identity token is issued.
    principal.SetDestinations(_ => [Destinations.AccessToken]);
    return principal;
}

static IResult Rejected(string error, string description) =>
    Results.Forbid(
        new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
        }),
        [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);

public partial class Program;
