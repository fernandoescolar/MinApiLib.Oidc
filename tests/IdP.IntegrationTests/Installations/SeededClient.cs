// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Installations;

/// <summary>
/// The client every installation is deployed with, through <c>IdP:Seed</c>. It signs with its own key
/// (<c>private_key_jwt</c> and request objects), whose public part only the configuration can register.
/// </summary>
public static class SeededClient
{
    public const string Id = "seeded";
    public const string Scope = "orders.read";

    public static ECDsaSecurityKey Key { get; } = new(ECDsa.Create(ECCurve.NamedCurves.nistP256)) { KeyId = "seeded-key" };

    public static Dictionary<string, string> Settings() => new()
    {
        ["IdP__Seed__ApiScopes__0__Name"] = Scope,
        ["IdP__Seed__ApiScopes__0__DisplayName"] = "Read orders",
        ["IdP__Seed__ApiScopes__1__Name"] = "orders.write",
        ["IdP__Seed__Clients__0__ClientId"] = Id,
        ["IdP__Seed__Clients__0__ClientSecrets__0__Type"] = "JWK",
        ["IdP__Seed__Clients__0__ClientSecrets__0__Value"] = Jwk.Public(Key).ToJsonString(),
        ["IdP__Seed__Clients__0__AllowedGrantTypes__0"] = "authorization_code",
        ["IdP__Seed__Clients__0__AllowedGrantTypes__1"] = "client_credentials",
        ["IdP__Seed__Clients__0__RedirectUris__0"] = OidcClient.RedirectUri,
        ["IdP__Seed__Clients__0__AllowedScopes__0"] = "openid",
        ["IdP__Seed__Clients__0__AllowedScopes__1"] = Scope
    };
}
