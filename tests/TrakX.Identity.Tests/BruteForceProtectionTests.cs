using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TrakX.Identity.Tests;

[Collection(IdentityCollection.Name)]
public sealed class BruteForceProtectionTests(IdentityApiFixture api)
{
    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string user, string password) =>
        client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password", ["client_id"] = "trakx-mobile",
            ["username"] = user, ["password"] = password, ["scope"] = "offline_access"
        }));

    [Fact]
    public async Task Repeated_attempts_for_one_username_are_rate_limited_with_retry_after()
    {
        var client = api.NewClient(new() { ["Identity:RateLimit:UsernamePermitLimit"] = "3", ["Identity:RateLimit:IpPermitLimit"] = "1000" });

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await LoginAsync(client, "ghost@trakx.local", "wrong")).StatusCode);

        var blocked = await LoginAsync(client, "ghost@trakx.local", "wrong");
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.True(blocked.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task Trailing_slash_on_the_token_path_is_throttled_too()
    {
        var client = api.NewClient(new() { ["Identity:RateLimit:IpPermitLimit"] = "2" });
        Task<HttpResponseMessage> Post() => client.PostAsync("/connect/token/", new FormUrlEncodedContent(new Dictionary<string, string>
            { ["grant_type"] = "password", ["client_id"] = "trakx-mobile", ["username"] = "x@trakx.local", ["password"] = "wrong" }));

        await Post();
        await Post();
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Post()).StatusCode);
    }

    [Fact]
    public async Task Requests_from_one_ip_are_rate_limited_across_usernames()
    {
        var client = api.NewClient(new() { ["Identity:RateLimit:IpPermitLimit"] = "3" });

        for (var i = 0; i < 3; i++)
            await LoginAsync(client, $"user{i}@trakx.local", "wrong");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await LoginAsync(client, "another@trakx.local", "wrong")).StatusCode);
    }

    [Fact]
    public async Task Account_locks_after_repeated_failures_and_rejects_even_the_correct_password()
    {
        const string email = "locked@trakx.local", password = "Correct-Horse-9!";
        await api.CreateUserAsync(email, password);
        var client = api.NewClient(new() { ["Identity:RateLimit:UsernamePermitLimit"] = "1000", ["Identity:RateLimit:IpPermitLimit"] = "1000" });

        for (var i = 0; i < 5; i++)
            await LoginAsync(client, email, "wrong-password");

        var response = await LoginAsync(client, email, password);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        // Identical to a wrong-password error, so lockout state isn't revealed.
        Assert.Equal("The username or password is invalid.", body.GetProperty("error_description").GetString());
    }

    [Fact]
    public async Task Unknown_and_wrong_password_errors_are_indistinguishable()
    {
        var client = api.NewClient(new() { ["Identity:RateLimit:UsernamePermitLimit"] = "1000", ["Identity:RateLimit:IpPermitLimit"] = "1000" });

        var unknown = await (await LoginAsync(client, "nobody@trakx.local", "x")).Content.ReadAsStringAsync();
        var wrong = await (await LoginAsync(client, IdentityApiFixture.Email, "x")).Content.ReadAsStringAsync();

        Assert.Equal(unknown, wrong);
    }
}
