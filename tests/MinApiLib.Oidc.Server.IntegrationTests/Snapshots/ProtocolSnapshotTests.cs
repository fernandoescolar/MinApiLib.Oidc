// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Snapshots;

/// <summary>
/// Snapshot tests of the public protocol surface: a change to these documents must be deliberate.
/// Accept an intended change by replacing the .verified.json file with the .received.json one.
/// </summary>
public class ProtocolSnapshotTests : IDisposable
{
    private readonly OidcServerPipeline _pipeline = new();

    public ProtocolSnapshotTests()
    {
        _pipeline.Clients.Add(new Client
        {
            ClientId = "client",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "api1" },
            Claims = { new ClientClaim("tenant", "contoso") }
        });
        _pipeline.IdentityScopes.AddRange([new IdentityResources.OpenId(), new IdentityResources.Profile()]);
        _pipeline.ApiScopes.Add(new ApiScope("api1"));
        _pipeline.ApiResources.Add(new ApiResource("https://api1.example") { Scopes = { "api1" } });
        _pipeline.Initialize();
    }

    public void Dispose()
    {
        _pipeline.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Discovery_document()
    {
        var json = await _pipeline.BackChannelClient.GetStringAsync(OidcServerPipeline.DiscoveryEndpoint, TestContext.Current.CancellationToken);

        // Without ML-DSA, which only some platforms have: PostQuantumSigningTests checks it.
        var document = JsonNode.Parse(json);
        foreach (var algorithms in document.AsObject().Select(p => p.Value).OfType<JsonArray>())
        {
            algorithms.RemoveAll(a => a is JsonValue value && value.GetValueKind() == JsonValueKind.String && value.ToString().StartsWith("ML-DSA-", StringComparison.Ordinal));
        }

        Snapshot.Match(document);
    }

    [Fact]
    public async Task Client_credentials_access_token()
    {
        var response = await _pipeline.BackChannelClient.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
        {
            Address = OidcServerPipeline.TokenEndpoint,
            ClientId = "client",
            ClientSecret = "secret",
            Scope = "api1"
        }, TestContext.Current.CancellationToken);
        Assert.False(response.IsError);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.AccessToken);
        var header = jwt.Header.Where(h => h.Key != "kid").ToDictionary(h => h.Key, h => h.Value?.ToString());
        var payload = JsonNode.Parse(jwt.Payload.SerializeToJson());

        var document = new JsonObject
        {
            ["response"] = new JsonObject { ["token_type"] = response.TokenType, ["expires_in"] = response.ExpiresIn, ["scope"] = response.Scope },
            ["header"] = JsonSerializer.SerializeToNode(header),
            ["payload"] = payload
        };

        Snapshot.Match(document, ["iat", "nbf", "exp", "jti"]);
    }
}
