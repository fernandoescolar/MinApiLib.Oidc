// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>How a client proves who it is: its secret (RFC 6749) or a signed assertion (RFC 7523).</summary>
public sealed class ClientAuthenticationTests(InstallationsFixture installations)
{
    private const string AssertionType = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";

    [Theory, EveryDatabase("client_secret_basic", "client_secret_post", "client_secret_jwt", "private_key_jwt", "private_key_jwt with ML-DSA", "private_key_jwt from the configuration")]
    public async Task A_client_authenticates_with_each_method(Database database, string method)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = method == "private_key_jwt from the configuration" ? new OidcClient(idp, SeededClient.Id, null) : await admin.CreateClientAsync(["client_credentials"]);
        (string, string)[] headers = [];
        var form = new Dictionary<string, string> { ["grant_type"] = "client_credentials", ["scope"] = SeededClient.Scope };
        switch (method)
        {
            case "client_secret_basic":
                headers = [("Authorization", "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{client.Id}:{Uri.EscapeDataString(client.Secret!)}")))];
                break;
            case "client_secret_post":
                form["client_id"] = client.Id;
                form["client_secret"] = client.Secret!;
                break;
            case "client_secret_jwt":
                var secret = (await admin.PostAsync($"clients/{client.Id}/secrets", new { type = "SymmetricKey" })).Value("value")!;
                await AddAssertionAsync(form, client, new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)));
                break;
            case "private_key_jwt":
                var key = Jwk.NewKey();
                await admin.PostAsync($"clients/{client.Id}/secrets", new { type = "JWK", value = Jwk.Public(key).ToJsonString() });
                await AddAssertionAsync(form, client, key);
                break;
            case "private_key_jwt with ML-DSA":
                var postQuantumKey = Jwk.NewPostQuantumKey();
                await admin.PostAsync($"clients/{client.Id}/secrets", new { type = "JWK", value = Jwk.Public(postQuantumKey).ToJsonString() });
                await AddAssertionAsync(form, client, postQuantumKey);
                break;
            default:
                await AddAssertionAsync(form, client, SeededClient.Key);
                break;
        }

        var token = (await idp.PostAsync("/connect/token", form, headers)).Succeeded();

        Assert.Equal(client.Id, new JsonWebToken(token.AccessToken).GetClaim("client_id").Value);
        if (form.ContainsKey("client_assertion"))
        {
            // An assertion is accepted once.
            (await idp.PostAsync("/connect/token", form)).Failed("invalid_client");
        }
    }

    [Theory, EveryDatabase]
    public async Task Wrong_credentials_are_refused(Database database)
    {
        var idp = await installations.GetAsync(database);
        var client = await (await idp.AdminAsync()).CreateClientAsync(["client_credentials"]);

        (await (client with { Secret = "wrong" }).TokenAsync("client_credentials")).Failed("invalid_client");
        (await (client with { Secret = null }).TokenAsync("client_credentials")).Failed("invalid_client");
        var form = new Dictionary<string, string> { ["grant_type"] = "client_credentials" };
        await AddAssertionAsync(form, new OidcClient(idp, SeededClient.Id, null), Jwk.NewKey());
        (await idp.PostAsync("/connect/token", form)).Failed("invalid_client");
    }

    private static async Task AddAssertionAsync(Dictionary<string, string> form, OidcClient client, SecurityKey key)
    {
        form["client_assertion_type"] = AssertionType;
        form["client_assertion"] = Jwk.Sign(key, client.Id, (await client.IdP.DiscoveryAsync()).TokenEndpoint, new() { ["sub"] = client.Id });
    }
}
