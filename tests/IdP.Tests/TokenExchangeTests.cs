// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests;

/// <summary>
/// Token exchange (RFC 8693) against the identity provider. The protocol itself is tested in the library; these
/// tests cover what the IdP adds: clients set up through the admin API, the IdP's claims, and its rules on users.
/// </summary>
public sealed class TokenExchangeTests(IdPFixture fixture)
{
    private const string TokenExchangeGrant = "urn:ietf:params:oauth:grant-type:token-exchange";
    private const string AccessTokenType = "urn:ietf:params:oauth:token-type:access_token";
    private const string RedirectUri = "https://client.example.com/cb";

    [Fact]
    public async Task Exchanges_a_user_token_for_one_with_the_claims_of_the_IdP_and_the_actor()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var subjectToken = await UserAccessTokenAsync(admin, IdPFixture.AdminUserName, IdPFixture.AdminPassword);
        var (exchangeId, exchangeSecret) = await CreateClientAsync(admin, "exchange", new { allowedGrantTypes = new[] { TokenExchangeGrant }, allowedScopes = new[] { "OidcServerApi" } });
        var (actorId, actorSecret) = await CreateClientAsync(admin, "actor", new { allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } });
        var actorToken = await TokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = actorId,
            ["client_secret"] = actorSecret,
            ["scope"] = "orders.read"
        });

        using var client = fixture.Factory.CreateClient();
        var response = await client.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = TokenExchangeGrant,
            ["client_id"] = exchangeId,
            ["client_secret"] = exchangeSecret,
            ["subject_token"] = subjectToken,
            ["subject_token_type"] = AccessTokenType,
            ["actor_token"] = actorToken,
            ["actor_token_type"] = AccessTokenType,
            ["scope"] = "OidcServerApi"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal(AccessTokenType, body.GetProperty("issued_token_type").GetString());
        var exchanged = body.GetProperty("access_token").GetString()!;
        var claims = Payload(exchanged);
        Assert.Equal(exchangeId, claims.GetProperty("client_id").GetString());
        Assert.Equal((await admin.GetJson("/api/account/me")).GetProperty("id").GetString(), claims.GetProperty("sub").GetString());
        Assert.Equal(["pwd"], claims.GetProperty("amr").EnumerateArray().Select(a => a.GetString()));
        Assert.Equal("admin", claims.GetProperty("role").GetString());
        Assert.Equal("local", claims.GetProperty("idp").GetString());
        Assert.Equal(actorId, claims.GetProperty("act").GetProperty("client_id").GetString());

        // The exchanged token works where the user's role is needed: the administration API.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", exchanged);
        Assert.Equal(HttpStatusCode.OK, (await client.Get("/api/admin/users")).StatusCode);
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("locked")]
    public async Task Refuses_the_token_of_a_user_who_can_no_longer_sign_in(string state)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = Features.TestData.NewName("user");
        var userId = await Features.TestData.CreateUserAsync(admin, userName);
        var subjectToken = await UserAccessTokenAsync(admin, userName, Features.TestData.Password);
        var (exchangeId, exchangeSecret) = await CreateClientAsync(admin, "exchange", new { allowedGrantTypes = new[] { TokenExchangeGrant }, allowedScopes = new[] { "orders.read" } });
        var exchange = new Dictionary<string, string>
        {
            ["grant_type"] = TokenExchangeGrant,
            ["client_id"] = exchangeId,
            ["client_secret"] = exchangeSecret,
            ["subject_token"] = subjectToken,
            ["subject_token_type"] = AccessTokenType,
            ["scope"] = "orders.read"
        };
        using var client = fixture.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.PostForm("/connect/token", exchange)).StatusCode);

        if (state == "disabled")
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{userId}", new { enabled = false })).StatusCode);
        }
        else
        {
            await Features.TestData.ChangeUserAsync(fixture, userId, async (users, user) => Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddHours(1))).Succeeded));
        }

        var response = await client.PostForm("/connect/token", exchange);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_grant", (await response.Json()).GetProperty("error").GetString());
    }

    /// <summary>A confidential client created through the admin API; answers its id and its initial secret.</summary>
    private static async Task<(string ClientId, string Secret)> CreateClientAsync(HttpClient admin, string prefix, object settings)
    {
        var clientId = Features.TestData.NewName(prefix);
        var body = JsonSerializer.SerializeToNode(settings)!.AsObject();
        body["clientId"] = clientId;
        var created = await admin.PostAsJsonAsync(new Uri("/api/admin/clients", UriKind.Relative), body, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (clientId, (await created.Json()).GetProperty("clientSecret").GetString()!);
    }

    /// <summary>An access token of the user, from the authorization code flow of a client created for it.</summary>
    private async Task<string> UserAccessTokenAsync(HttpClient admin, string userName, string password)
    {
        var (clientId, secret) = await CreateClientAsync(admin, "app", new
        {
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { RedirectUri },
            allowedScopes = new[] { "openid", "profile", "orders.read" }
        });

        using var browser = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(browser, userName, password)).StatusCode);
        var verifier = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var authorize = await browser.Get("/connect/authorize?client_id=" + clientId + "&redirect_uri=" + Uri.EscapeDataString(RedirectUri)
            + "&response_type=code&scope=" + Uri.EscapeDataString("openid profile orders.read") + "&code_challenge=" + challenge + "&code_challenge_method=S256");
        Assert.Equal(HttpStatusCode.Redirect, authorize.StatusCode);
        var code = System.Web.HttpUtility.ParseQueryString(authorize.Headers.Location!.Query)["code"];
        Assert.NotNull(code);

        return await TokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = RedirectUri,
            ["client_id"] = clientId,
            ["client_secret"] = secret,
            ["code_verifier"] = verifier
        });
    }

    private async Task<string> TokenAsync(Dictionary<string, string> form)
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.PostForm("/connect/token", form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Json()).GetProperty("access_token").GetString()!;
    }

    private static JsonElement Payload(string jwt)
    {
        var part = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        return JsonElement.Parse(Convert.FromBase64String(part.PadRight(part.Length + ((4 - (part.Length % 4)) % 4), '=')));
    }

    private static string Base64UrlEncode(byte[] bytes) => System.Buffers.Text.Base64Url.EncodeToString(bytes);
}
