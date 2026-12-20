// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>An authorization request with PKCE, a state and a nonce. Each parameter can be changed, or removed with null.</summary>
public sealed class AuthorizationRequest
{
    public AuthorizationRequest(OidcClient client, string scope, params (string Name, string? Value)[] changes)
    {
        Client = client;
        Parameters = new(StringComparer.Ordinal)
        {
            ["client_id"] = client.Id,
            ["redirect_uri"] = OidcClient.RedirectUri,
            ["response_type"] = "code",
            ["scope"] = scope,
            ["state"] = State,
            ["nonce"] = Nonce,
            ["code_challenge"] = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(Verifier))),
            ["code_challenge_method"] = "S256"
        };
        foreach (var (name, value) in changes)
        {
            if (value == null)
            {
                Parameters.Remove(name);
            }
            else
            {
                Parameters[name] = value;
            }
        }
    }

    public OidcClient Client { get; }

    public string Verifier { get; } = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public string State { get; } = Guid.NewGuid().ToString("N");

    public string Nonce { get; } = Guid.NewGuid().ToString("N");

    public Dictionary<string, string> Parameters { get; }

    public string Url => "/connect/authorize?" + string.Join('&', Parameters.Select(p => p.Key + "=" + Uri.EscapeDataString(p.Value)));

    /// <summary>Redeems the code of the response.</summary>
    public Task<OAuthResponse> RedeemAsync(BrowserPage response, params (string Name, string Value)[] more)
        => Client.TokenAsync("authorization_code", [("code", response.IsApplication()["code"] ?? string.Empty), ("redirect_uri", OidcClient.RedirectUri), ("code_verifier", Verifier), .. more]);
}
