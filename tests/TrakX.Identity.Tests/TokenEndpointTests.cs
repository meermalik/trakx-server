using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrakX.Identity.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace TrakX.Identity.Tests;

/// <summary>Boots Identity against a throwaway PostgreSQL container (requires Docker).</summary>
[CollectionDefinition(Name)]
public sealed class IdentityCollection : ICollectionFixture<IdentityApiFixture>
{
    public const string Name = "identity";
}

public sealed class IdentityApiFixture : IAsyncLifetime
{
    public const string Email = "tester@trakx.local";
    public const string Password = "Correct-Horse-9!";

    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17-bookworm").Build();
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    public HttpClient NewClient() => _factory!.CreateClient();

    /// <summary>A separate app instance (own rate-limit counters) with overridden settings, sharing the same database.</summary>
    public HttpClient NewClient(Dictionary<string, string?> settings) =>
        _factory!.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(settings))).CreateClient();

    public async Task CreateUserAsync(string email, string password)
    {
        using var scope = _factory!.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await users.CreateAsync(new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email }, password);
        Assert.True(result.Succeeded);
    }

    public async Task ChangePasswordAsync(string email, string newPassword)
    {
        using var scope = _factory!.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await users.FindByEmailAsync(email))!;
        Assert.True((await users.RemovePasswordAsync(user)).Succeeded);
        Assert.True((await users.AddPasswordAsync(user, newPassword)).Succeeded);
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        // Environment variables are read by the minimal-hosting Program before the factory can override anything.
        Environment.SetEnvironmentVariable("ConnectionStrings__Identity", _db.GetConnectionString());
        Environment.SetEnvironmentVariable("Identity__Seed__AdminEmail", Email);
        Environment.SetEnvironmentVariable("Identity__Seed__AdminPassword", Password);
        _factory = new WebApplicationFactory<Program>();
        Client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        await _db.DisposeAsync();
    }
}

[Collection(IdentityCollection.Name)]
public sealed class TokenEndpointTests(IdentityApiFixture api)
{
    private static FormUrlEncodedContent Form(params (string, string)[] fields) =>
        new(fields.Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2)));

    private Task<HttpResponseMessage> PasswordLoginAsync(string password) =>
        api.Client.PostAsync("/connect/token", Form(
            ("grant_type", "password"), ("client_id", "trakx-mobile"),
            ("username", IdentityApiFixture.Email), ("password", password), ("scope", "offline_access")));

    [Fact]
    public async Task Password_login_returns_signed_jwt_and_refresh_token_that_can_be_redeemed()
    {
        var login = await PasswordLoginAsync(IdentityApiFixture.Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(90L * 24 * 3600, body.GetProperty("refresh_token_expires_in").GetInt64());
        Assert.Equal(3, body.GetProperty("access_token").GetString()!.Split('.').Length); // JWS, not an encrypted JWE

        var refresh = await api.Client.PostAsync("/connect/token", Form(
            ("grant_type", "refresh_token"), ("client_id", "trakx-mobile"),
            ("refresh_token", body.GetProperty("refresh_token").GetString()!)));
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    private static JsonElement Payload(string jwt)
    {
        var part = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        part = part.PadRight(part.Length + (4 - part.Length % 4) % 4, '=');
        return JsonDocument.Parse(Convert.FromBase64String(part)).RootElement;
    }

    [Fact]
    public async Task Access_token_carries_role_and_userId_for_both_login_and_refresh()
    {
        var login = await (await PasswordLoginAsync(IdentityApiFixture.Password)).Content.ReadFromJsonAsync<JsonElement>();
        var refresh = await (await api.Client.PostAsync("/connect/token", Form(
            ("grant_type", "refresh_token"), ("client_id", "trakx-mobile"),
            ("refresh_token", login.GetProperty("refresh_token").GetString()!)))).Content.ReadFromJsonAsync<JsonElement>();

        foreach (var token in new[] { login, refresh })
        {
            var claims = Payload(token.GetProperty("access_token").GetString()!);
            Assert.Equal("END USER", claims.GetProperty("role").GetString());
            Assert.Equal(IdentityApiFixture.Email, claims.GetProperty("userId").GetString());
            Assert.False(claims.TryGetProperty("permissions", out _));
            Assert.True(Guid.TryParse(claims.GetProperty("sub").GetString(), out _));
        }
    }

    [Fact]
    public async Task Refresh_token_stops_working_after_a_password_change_and_stamp_is_not_in_the_access_token()
    {
        const string email = "stamp@trakx.local";
        await api.CreateUserAsync(email, "Original!Pass123");
        var login = await (await api.Client.PostAsync("/connect/token", Form(
            ("grant_type", "password"), ("client_id", "trakx-mobile"), ("username", email),
            ("password", "Original!Pass123"), ("scope", "offline_access")))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(Payload(login.GetProperty("access_token").GetString()!).TryGetProperty("security_stamp", out _));

        await api.ChangePasswordAsync(email, "Changed!Pass12345");

        var refresh = await api.Client.PostAsync("/connect/token", Form(
            ("grant_type", "refresh_token"), ("client_id", "trakx-mobile"),
            ("refresh_token", login.GetProperty("refresh_token").GetString()!)));
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_rejected_with_invalid_grant()
    {
        var response = await PasswordLoginAsync("not-the-password");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invalid_grant", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Grant_type_client_id_and_scope_can_be_sent_as_headers()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
        {
            Content = Form(("username", IdentityApiFixture.Email), ("password", IdentityApiFixture.Password)),
        };
        request.Headers.Add("X-Grant-Type", "password");
        request.Headers.Add("X-Client-Id", "trakx-mobile");
        request.Headers.Add("X-Scope", "offline_access");

        var response = await api.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("refresh_token", body);
    }

    [Fact]
    public async Task Logout_via_revoke_makes_the_refresh_token_unusable()
    {
        var login = await PasswordLoginAsync(IdentityApiFixture.Password);
        var refreshToken = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refresh_token").GetString()!;

        var revoke = await api.Client.PostAsync("/connect/revoke", Form(("client_id", "trakx-mobile"), ("token", refreshToken)));
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);

        var replay = await api.Client.PostAsync("/connect/token", Form(
            ("grant_type", "refresh_token"), ("client_id", "trakx-mobile"), ("refresh_token", refreshToken)));
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
    }

    [Fact]
    public async Task Jwks_endpoint_publishes_a_signing_key()
    {
        var jwks = await api.Client.GetFromJsonAsync<JsonElement>("/.well-known/jwks");
        Assert.True(jwks.GetProperty("keys").GetArrayLength() >= 1);
    }
}
