// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.TrustedIssuers;

internal static class TrustedIssuerTestData
{
    public static readonly ECDsaSecurityKey Key = new(ECDsa.Create(ECCurve.NamedCurves.nistP256)) { KeyId = "test" };

    public static string NewIssuer() => $"https://{TestData.NewName("issuer")}.example";

    public static string KeySet(MlDsaSecurityKey key)
        => JsonSerializer.Serialize(new { keys = new[] { new { kty = "AKP", alg = key.MLDsa.Algorithm.Name, kid = key.KeyId, pub = Base64UrlEncoder.Encode(key.MLDsa.ExportMLDsaPublicKey()) } } });

    public static string KeySet(bool withPrivateKey = false)
    {
        var key = Key.ECDsa.ExportParameters(withPrivateKey);
        var jwk = new Dictionary<string, string>
        {
            ["kty"] = "EC",
            ["crv"] = "P-256",
            ["kid"] = Key.KeyId,
            ["x"] = Base64UrlEncoder.Encode(key.Q.X),
            ["y"] = Base64UrlEncoder.Encode(key.Q.Y)
        };
        if (withPrivateKey)
        {
            jwk["d"] = Base64UrlEncoder.Encode(key.D);
        }

        return JsonSerializer.Serialize(new { keys = new[] { jwk } });
    }
}
