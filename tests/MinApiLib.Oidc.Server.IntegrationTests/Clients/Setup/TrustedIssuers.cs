// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Clients.Setup;

internal static class TrustedIssuers
{
    public const string Partner = "https://partner.example";
    public const string Limited = "https://limited.example";
    public const string Disabled = "https://disabled.example";

    public static readonly ECDsaSecurityKey Key = new(ECDsa.Create(ECCurve.NamedCurves.nistP256)) { KeyId = "partner-1" };

    public static IEnumerable<TrustedIssuer> Get() =>
    [
        new TrustedIssuer { Issuer = Partner, JsonWebKeySet = KeySet() },
        new TrustedIssuer { Issuer = Limited, JsonWebKeySet = KeySet(), AllowedClients = { "client.jwtbearer" }, AllowedScopes = { "api1" } },
        new TrustedIssuer { Issuer = Disabled, JsonWebKeySet = KeySet(), Enabled = false }
    ];

    public static string KeySet()
    {
        var key = Key.ECDsa.ExportParameters(includePrivateParameters: false);
        return new JsonObject
        {
            ["keys"] = new JsonArray(new JsonObject
            {
                ["kty"] = "EC",
                ["crv"] = "P-256",
                ["kid"] = Key.KeyId,
                ["use"] = "sig",
                ["x"] = Base64Url.EncodeToString(key.Q.X!),
                ["y"] = Base64Url.EncodeToString(key.Q.Y!)
            })
        }.ToJsonString();
    }
}
