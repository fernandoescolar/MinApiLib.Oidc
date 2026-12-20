// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features;

/// <summary>
/// A WebAuthn authenticator in memory: it answers the options of the server with a passkey of its own (ES256, "none"
/// attestation), and signs in with it, as a browser and a security key would.
/// </summary>
internal sealed class FakeAuthenticator : IDisposable
{
    public const string Origin = "http://localhost";

    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private uint _counter;

    public byte[] CredentialId { get; } = RandomNumberGenerator.GetBytes(16);

    /// <summary>The id of the passkey as the account API shows it.</summary>
    public string Id => System.Buffers.Text.Base64Url.EncodeToString(CredentialId);

    public string UserHandle { get; private set; } = string.Empty;

    public string RpId { get; private set; } = "localhost";

    /// <summary>The credential, as the browser would send it, for the creation options of the server.</summary>
    public string Create(string creationOptionsJson)
    {
        var options = JsonElement.Parse(creationOptionsJson);
        if (options.TryGetProperty("rp", out var rp) && rp.TryGetProperty("id", out var rpId) && rpId.GetString() is { Length: > 0 } id)
        {
            RpId = id;
        }

        UserHandle = options.GetProperty("user").GetProperty("id").GetString()!;
        var clientData = ClientData("webauthn.create", options.GetProperty("challenge").GetString()!);

        var parameters = _key.ExportParameters(includePrivateParameters: false);
        var coseKey = Concat([0xA5, 0x01, 0x02, 0x03, 0x26, 0x20, 0x01, 0x21], Bytes(parameters.Q.X!), [0x22], Bytes(parameters.Q.Y!));
        var attestedCredential = Concat(new byte[16], [(byte)(CredentialId.Length >> 8), (byte)CredentialId.Length], CredentialId, coseKey);
        var authenticatorData = Concat(SHA256.HashData(Encoding.UTF8.GetBytes(RpId)), [0x45], Counter(), attestedCredential);
        var attestationObject = Concat([0xA3], Text("fmt"), Text("none"), Text("attStmt"), [0xA0], Text("authData"), Bytes(authenticatorData));

        return JsonSerializer.Serialize(new
        {
            id = Id,
            rawId = Id,
            type = "public-key",
            authenticatorAttachment = "cross-platform",
            response = new
            {
                clientDataJSON = Encode(clientData),
                attestationObject = Encode(attestationObject),
                transports = new[] { "usb" }
            },
            clientExtensionResults = new { }
        });
    }

    /// <summary>The assertion, as the browser would send it, for the request options of the server.</summary>
    public string Sign(string requestOptionsJson)
    {
        var options = JsonElement.Parse(requestOptionsJson);
        var clientData = ClientData("webauthn.get", options.GetProperty("challenge").GetString()!);
        var authenticatorData = Concat(SHA256.HashData(Encoding.UTF8.GetBytes(RpId)), [0x05], Counter());
        var signature = _key.SignData(Concat(authenticatorData, SHA256.HashData(clientData)), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);

        return JsonSerializer.Serialize(new
        {
            id = Id,
            rawId = Id,
            type = "public-key",
            authenticatorAttachment = "cross-platform",
            response = new
            {
                clientDataJSON = Encode(clientData),
                authenticatorData = Encode(authenticatorData),
                signature = Encode(signature),
                userHandle = UserHandle
            },
            clientExtensionResults = new { }
        });
    }

    public void Dispose() => _key.Dispose();

    private static byte[] ClientData(string type, string challenge)
        => JsonSerializer.SerializeToUtf8Bytes(new { type, challenge, origin = Origin, crossOrigin = false });

    private byte[] Counter()
    {
        var counter = ++_counter;
        return [(byte)(counter >> 24), (byte)(counter >> 16), (byte)(counter >> 8), (byte)counter];
    }

    private static string Encode(byte[] bytes) => System.Buffers.Text.Base64Url.EncodeToString(bytes);

    /// <summary>A CBOR text string.</summary>
    private static byte[] Text(string value) => Concat(Header(0x60, value.Length), Encoding.UTF8.GetBytes(value));

    /// <summary>A CBOR byte string.</summary>
    private static byte[] Bytes(byte[] value) => Concat(Header(0x40, value.Length), value);

    private static byte[] Header(byte majorType, int length) => length switch
    {
        < 24 => [(byte)(majorType | length)],
        < 256 => [(byte)(majorType | 24), (byte)length],
        _ => [(byte)(majorType | 25), (byte)(length >> 8), (byte)length]
    };

    private static byte[] Concat(params byte[][] parts) => [.. parts.SelectMany(p => p)];
}
