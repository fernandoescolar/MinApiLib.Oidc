// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>OpenID Connect Discovery 1.0: the document describes everything the other tests use.</summary>
public sealed class DiscoveryTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task The_document_announces_what_the_server_supports(Database database)
    {
        var idp = await installations.GetAsync(database);

        var document = (await idp.GetAsync("/.well-known/openid-configuration")).Succeeded().Body;

        var origin = idp.Address.ToString().TrimEnd('/');
        Assert.Equal(origin, document.GetProperty("issuer").GetString());
        foreach (var (name, path) in new[]
        {
            ("authorization_endpoint", "authorize"), ("token_endpoint", "token"), ("userinfo_endpoint", "userinfo"), ("end_session_endpoint", "endsession"), ("revocation_endpoint", "revocation"),
            ("introspection_endpoint", "introspect"), ("device_authorization_endpoint", "deviceauthorization"), ("pushed_authorization_request_endpoint", "par")
        })
        {
            Assert.Equal($"{origin}/connect/{path}", document.GetProperty(name).GetString());
        }

        foreach (var name in new[]
        {
            "authorization_response_iss_parameter_supported", "request_parameter_supported", "frontchannel_logout_supported", "frontchannel_logout_session_supported",
            "backchannel_logout_supported", "backchannel_logout_session_supported"
        })
        {
            Assert.True(document.GetProperty(name).GetBoolean(), name);
        }

        Contains(document, "scopes_supported", "openid", "profile", "email", "phone", "roles", "offline_access", SeededClient.Scope);
        Contains(document, "response_types_supported", "code", "code id_token");
        Contains(document, "response_modes_supported", "query", "fragment", "form_post");
        Contains(document, "grant_types_supported", "authorization_code", "client_credentials", "refresh_token", "urn:ietf:params:oauth:grant-type:device_code",
            "urn:ietf:params:oauth:grant-type:token-exchange", "urn:ietf:params:oauth:grant-type:jwt-bearer");
        Contains(document, "token_endpoint_auth_methods_supported", "client_secret_basic", "client_secret_post", "private_key_jwt", "client_secret_jwt");
        Contains(document, "dpop_signing_alg_values_supported", "ES256", "ML-DSA-65");
        Assert.Equal(["S256"], document.GetProperty("code_challenge_methods_supported").EnumerateArray().Select(v => v.GetString()));
    }

    [Theory, EveryDatabase]
    public async Task The_document_of_oauth_says_nothing_of_openid_connect(Database database)
    {
        var idp = await installations.GetAsync(database);

        var document = (await idp.GetAsync("/.well-known/oauth-authorization-server")).Succeeded().Body;

        Assert.Equal(idp.Address.ToString().TrimEnd('/'), document.GetProperty("issuer").GetString());
        Contains(document, "scopes_supported", "offline_access", SeededClient.Scope);
        Assert.DoesNotContain("openid", document.GetProperty("scopes_supported").EnumerateArray().Select(v => v.GetString()));
        Assert.False(document.TryGetProperty("userinfo_endpoint", out _));
    }

    [Theory, EveryDatabase]
    public async Task The_key_set_has_only_public_keys(Database database)
    {
        var idp = await installations.GetAsync(database);

        var keys = (await idp.GetAsync("/.well-known/openid-configuration/jwks")).Succeeded().Body.GetProperty("keys").EnumerateArray().ToList();

        Assert.Equal(["ML-DSA-65", "RS256"], keys.Select(key => key.GetProperty("alg").GetString()).Order());
        Assert.All(keys, key => Assert.Empty(key.EnumerateObject().Select(p => p.Name).Intersect(["d", "p", "q", "dp", "dq", "qi", "k", "priv"])));
    }

    private static void Contains(JsonElement document, string name, params string[] values)
        => Assert.Empty(values.Except(document.GetProperty(name).EnumerateArray().Select(v => v.GetString()!)));
}
