// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Discovery;

/// <summary>The metadata for clients of plain OAuth (RFC 8414).</summary>
public sealed class OAuthMetadataTests : IDisposable
{
    private const string Endpoint = OidcServerPipeline.BaseUrl + "/.well-known/oauth-authorization-server";

    private readonly OidcServerPipeline _pipeline = new();

    public OAuthMetadataTests()
    {
        _pipeline.IdentityScopes.Add(new IdentityResources.OpenId());
        _pipeline.IdentityScopes.Add(new IdentityResources.Profile());
        _pipeline.ApiScopes.Add(new ApiScope("api1"));
        _pipeline.Initialize();
    }

    public void Dispose() => _pipeline.Dispose();

    private async Task<JsonObject> ReadAsync(string url)
        => JsonNode.Parse(await _pipeline.BackChannelClient.GetStringAsync(url, TestContext.Current.CancellationToken)).AsObject();

    private static string[] Strings(JsonNode node) => node.AsArray().Select(v => v.ToString()).ToArray();

    [Fact]
    public async Task It_has_the_endpoints_of_the_discovery_document()
    {
        var metadata = await ReadAsync(Endpoint);
        var discovery = await ReadAsync(OidcServerPipeline.DiscoveryEndpoint);

        foreach (var name in new[] { "issuer", "authorization_endpoint", "token_endpoint", "jwks_uri", "revocation_endpoint", "introspection_endpoint", "device_authorization_endpoint" })
        {
            Assert.Equal(discovery[name].ToString(), metadata[name].ToString());
        }

        Assert.Equal(["S256"], Strings(metadata["code_challenge_methods_supported"]));
    }

    [Fact]
    public async Task It_has_nothing_of_openid_connect()
    {
        var metadata = await ReadAsync(Endpoint);

        foreach (var name in new[]
        {
            "userinfo_endpoint", "end_session_endpoint", "check_session_iframe", "frontchannel_logout_supported", "backchannel_logout_supported",
            "claims_supported", "id_token_signing_alg_values_supported", "subject_types_supported"
        })
        {
            Assert.False(metadata.ContainsKey(name), name);
        }

        Assert.Equal(["api1", "offline_access"], Strings(metadata["scopes_supported"]).Order());
        Assert.Equal(["code"], Strings(metadata["response_types_supported"]));
    }

    [Fact]
    public async Task It_is_off_when_discovery_is_off()
    {
        _pipeline.Options.Endpoints.EnableDiscoveryEndpoint = false;

        var response = await _pipeline.BackChannelClient.GetAsync(Endpoint, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
