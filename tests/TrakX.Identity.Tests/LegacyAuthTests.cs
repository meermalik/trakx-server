using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TrakX.Identity.Tests;

/// <summary>Contract tests for the existing Mobile API auth routes (/mobile/auth/*).</summary>
[Collection(IdentityCollection.Name)]
public sealed class LegacyAuthTests(IdentityApiFixture api)
{
    private static object Credentials(string password) =>
        new { username = IdentityApiFixture.Email, password, rememberMe = true };

    [Fact]
    public async Task Login_returns_envelope_with_tokens_and_sets_cookies()
    {
        var client = api.NewClient();
        var response = await client.PostAsJsonAsync("/mobile/auth/login", Credentials(IdentityApiFixture.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("success").GetBoolean());
        var data = body.GetProperty("data");
        Assert.False(string.IsNullOrEmpty(data.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(data.GetProperty("refreshToken").GetString()));
        Assert.Equal("PT15M", data.GetProperty("expiresIn").GetString());
        Assert.Equal("30", data.GetProperty("refreshTokenExpiresIn").GetString());

        var cookies = response.Headers.GetValues("Set-Cookie").ToList();
        Assert.Contains(cookies, c => c.StartsWith("access_token=") && c.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(cookies, c => c.StartsWith("refresh_token="));
    }

    [Fact]
    public async Task Login_with_wrong_password_is_401_failure_envelope()
    {
        var response = await api.NewClient().PostAsJsonAsync("/mobile/auth/login", Credentials("nope"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task Refresh_rotates_the_refresh_token_using_the_cookie()
    {
        var client = api.NewClient();
        var login = await (await client.PostAsJsonAsync("/mobile/auth/login", Credentials(IdentityApiFixture.Password)))
            .Content.ReadFromJsonAsync<JsonElement>();
        var oldRefresh = login.GetProperty("data").GetProperty("refreshToken").GetString();

        var refresh = await client.PostAsync("/mobile/auth/refresh", null);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var data = (await refresh.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.NotEqual(oldRefresh, data.GetProperty("refreshToken").GetString());
        Assert.False(string.IsNullOrEmpty(data.GetProperty("accessToken").GetString()));
    }

    [Fact]
    public async Task Refresh_without_cookie_is_401()
    {
        var response = await api.NewClient().PostAsync("/mobile/auth/refresh", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token_and_clears_cookies()
    {
        var client = api.NewClient();
        var login = await (await client.PostAsJsonAsync("/mobile/auth/login", Credentials(IdentityApiFixture.Password)))
            .Content.ReadFromJsonAsync<JsonElement>();
        var refreshToken = login.GetProperty("data").GetProperty("refreshToken").GetString()!;

        var logout = await client.PostAsync("/mobile/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Contains(logout.Headers.GetValues("Set-Cookie"), c => c.StartsWith("refresh_token=;"));

        // The token itself must be dead, not just the cookie.
        var replay = await api.Client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = "trakx-mobile",
            ["refresh_token"] = refreshToken
        }));
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
    }
}
