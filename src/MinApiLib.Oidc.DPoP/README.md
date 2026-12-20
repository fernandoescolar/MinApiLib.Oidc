# MinApiLib.Oidc.DPoP

The building blocks of DPoP ([RFC 9449](https://www.rfc-editor.org/rfc/rfc9449), OAuth 2.0 Demonstrating Proof of
Possession), shared by the clients ([MinApiLib.Oidc.Http](../MinApiLib.Oidc.Http/README.md),
[MinApiLib.Oidc.Authentication](../MinApiLib.Oidc.Authentication/README.md)), the APIs
([MinApiLib.Oidc.JwtBearer](../MinApiLib.Oidc.JwtBearer/README.md)) and the server
([MinApiLib.Oidc.Server](../MinApiLib.Oidc.Server/README.md)). It only depends on
`Microsoft.IdentityModel.JsonWebTokens`, and targets `net10.0` and `net11.0`.

Most applications use it through those packages. Use it directly for requests you build yourself.

## Keys

```csharp
using var key = DPoPKey.CreateECDsa();          // ES256; or DPoPKey.CreateRsa() for PS256
var jwk = key.ToJwk();                          // the private key as a JWK, to store it protected
using var again = DPoPKey.FromJwk(jwk);
```

`DPoPKey.CreateMLDsa()` creates a post-quantum key (`ML-DSA-65`), where `MLDsa.IsSupported`: .NET 10 or later with
OpenSSL 3.5, for example. Its proofs have about 8 KB, so check the header limits of what is in front of the server. The
validator accepts the three ML-DSA algorithms on those platforms.

`key.Thumbprint` is the RFC 7638 thumbprint that bound tokens carry in `cnf.jkt` and that `dpop_jkt` sends.
`DPoPKey.ComputeThumbprint` computes it for any public JWK.

## Proofs

```csharp
var proof = DPoPProof.Create(key, HttpMethod.Get, new Uri("https://orders.example.com/orders"), accessToken, nonce);
request.Headers.Add(DPoPConstants.HeaderName, proof);
```

Each proof has a new `jti`, the method (`htm`), the URL without query or fragment (`htu`), the time (`iat`), and,
when given, the access token hash (`ath`) and the server's nonce. `DPoPProof.HashAccessToken` computes `ath`.

## Nonces

`DPoPNonceStore` keeps the last `DPoP-Nonce` each server sent, by origin, to put in the next proofs.

## Validating proofs

Servers check proofs with `DPoPProofValidator`: the form of the proof, its signature by the key in its header, the
method and URL, its age, the access token hash, and that its `jti` was not seen before. The token endpoint of
[MinApiLib.Oidc.Server](../MinApiLib.Oidc.Server/README.md) and the APIs of
[MinApiLib.Oidc.JwtBearer](../MinApiLib.Oidc.JwtBearer/README.md) use it, with the same rules and error messages.

```csharp
var validator = new DPoPProofValidator(new DPoPProofValidationOptions(), new InMemoryDPoPReplayCache(TimeProvider.System), TimeProvider.System);
var result = await validator.ValidateAsync(proof, "GET", requestUrl, accessToken);
// result.IsValid, result.Error, result.Thumbprint (compare it with cnf.jkt), result.Nonce
```

`IDPoPReplayCache` remembers the accepted proofs. `InMemoryDPoPReplayCache` serves a single instance; APIs on several
instances need a shared one, such as `DistributedDPoPReplayCache` in
[MinApiLib.Oidc.JwtBearer](../MinApiLib.Oidc.JwtBearer/README.md), which does all of this for ASP.NET Core APIs.

## Names

`DPoPConstants` has the headers, the token type, the `typ` of proofs, the `dpop_jkt` parameter, the discovery
metadata, the errors (`invalid_dpop_proof`, `use_dpop_nonce`) and the claims of the RFC.

## License

Apache License 2.0, like MinApiLib.Oidc.Server. The repository's [NOTICE](../../NOTICE) holds the attribution.
