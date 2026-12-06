using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using TrakX.Identity.Api.Security;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using TrakX.Identity.Infrastructure;
using TrakX.Identity.Infrastructure.Persistence;
using TrakX.Identity.Infrastructure.Seeding;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddSingleton<UserLock>();
builder.Services.AddOptions<AuthThrottleOptions>()
    .Bind(builder.Configuration.GetSection("Identity:RateLimit"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOpenIddict()
    .AddServer(server =>
    {
        server.SetTokenEndpointUris("/connect/token");
        server.SetRevocationEndpointUris("/connect/revoke");
        server.AllowPasswordFlow().AllowRefreshTokenFlow();
        server.RegisterScopes(Scopes.Email, Scopes.Roles, Scopes.OfflineAccess);

        server.SetAccessTokenLifetime(TimeSpan.FromMinutes(builder.Configuration.GetRequired<int>("Identity:Tokens:AccessTokenMinutes")));
        var refreshLifetime = TimeSpan.FromDays(builder.Configuration.GetRequired<int>("Identity:Tokens:RefreshTokenDays"));
        server.SetRefreshTokenLifetime(refreshLifetime);
        // Standard responses only report the access token's expires_in, so add the refresh token's too (seconds).
        server.AddEventHandler<OpenIddictServerEvents.ApplyTokenResponseContext>(handler =>
            handler.UseInlineHandler(context =>
            {
                if (!string.IsNullOrEmpty(context.Response.RefreshToken))
                    context.Response["refresh_token_expires_in"] = (long)refreshLifetime.TotalSeconds;
                return default;
            }));

        var issuerSetting = builder.Configuration["Identity:Issuer"];
        if (!builder.Environment.IsDevelopment()
            && !(Uri.TryCreate(issuerSetting, UriKind.Absolute, out var secureIssuer) && secureIssuer.Scheme == Uri.UriSchemeHttps))
            throw new InvalidOperationException("Identity:Issuer must be an absolute https URL outside Development.");
        if (issuerSetting is { Length: > 0 })
            server.SetIssuer(new Uri(issuerSetting));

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

if (app.Configuration.GetRequired<bool>("Identity:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().MigrateAndSeedAsync(CancellationToken.None);
}

if (app.Configuration.GetRequired<bool>("Identity:UseForwardedHeaders"))
{
    // Only enable behind a trusted reverse proxy; otherwise clients could spoof X-Forwarded-For and dodge the IP limit.
    app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto });
}

if (!app.Environment.IsDevelopment()) app.UseHsts();

app.UseMiddleware<HeaderParametersMiddleware>();
app.UseMiddleware<AuthThrottleMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapPost("/connect/token", HandleTokenAsync);

app.Run();

static async Task<IResult> HandleTokenAsync(
    HttpContext context, UserManager<ApplicationUser> users, UserLock userLock)
{
    var request = context.GetOpenIddictServerRequest()
        ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

    if (request.IsPasswordGrantType())
    {
        var user = await users.FindByNameAsync(request.Username!) ?? await users.FindByEmailAsync(request.Username!);
        if (user is null)
        {
            // Spend the same hashing time as a real check so response timing doesn't reveal which usernames exist.
            users.PasswordHasher.HashPassword(new ApplicationUser(), request.Password!);
            return Rejected(Errors.InvalidGrant, "The username or password is invalid.");
        }

        using (await userLock.AcquireAsync(user.Id, context.RequestAborted))
        {
            // Same message as a wrong password, so a locked account can't be told apart from a bad credential.
            // A real hash runs first so a locked account doesn't answer measurably faster.
            var passwordOk = await users.CheckPasswordAsync(user, request.Password!);
            if (await users.IsLockedOutAsync(user))
                return Rejected(Errors.InvalidGrant, "The username or password is invalid.");

            if (!passwordOk)
            {
                await users.AccessFailedAsync(user);
                return Rejected(Errors.InvalidGrant, "The username or password is invalid.");
            }

            await users.ResetAccessFailedCountAsync(user);
        }

        return Results.SignIn(await BuildPrincipalAsync(user, request.GetScopes(), users), authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    if (request.IsRefreshTokenGrantType())
    {
        var result = await context.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var user = result.Principal is null ? null : await users.FindByIdAsync(result.Principal.GetClaim(Claims.Subject)!);
        // The stamp changes on password change/reset, which must end every session issued before it.
        if (user is null || await users.IsLockedOutAsync(user)
            || result.Principal!.GetClaim(Program.SecurityStampClaim) != await users.GetSecurityStampAsync(user))
            return Rejected(Errors.InvalidGrant, "The refresh token is no longer valid.");

        return Results.SignIn(await BuildPrincipalAsync(user, result.Principal!.GetScopes(), users), authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    throw new InvalidOperationException("The specified grant type is not supported.");
}

static async Task<ClaimsPrincipal> BuildPrincipalAsync(
    ApplicationUser user, IEnumerable<string> scopes, UserManager<ApplicationUser> users)
{
    var identity = new ClaimsIdentity(
        authenticationType: "OpenIddict.Server.AspNetCore", nameType: Claims.Name, roleType: Claims.Role);
    identity.SetClaim(Claims.Subject, user.Id.ToString())
        .SetClaim(Claims.Name, user.DisplayName ?? user.UserName)
        .SetClaim(Claims.Email, user.Email)
        .SetClaim("userId", user.UserName)
        .SetClaim(Program.SecurityStampClaim, await users.GetSecurityStampAsync(user));

    // Roles are read on every issue and refresh, so changes apply at the next token.
    var roleNames = await users.GetRolesAsync(user);
    identity.SetClaims(Claims.Role, [.. roleNames]);

    var principal = new ClaimsPrincipal(identity);
    principal.SetScopes(scopes);
    // Claims go into the access token only; no identity token is issued.
    // The security stamp stays in the refresh token only.
    principal.SetDestinations(claim => claim.Type == Program.SecurityStampClaim ? [] : [Destinations.AccessToken]);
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

public partial class Program
{
    internal const string SecurityStampClaim = "security_stamp";
}
