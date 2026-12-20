// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Security;

/// <summary>Encrypts assertions (XML Encryption): AES with a new key each time, and that key with the RSA key of the application.</summary>
public static class SamlEncryption
{
    /// <summary>The identifier of AES-256-GCM.</summary>
    public const string Aes256Gcm = "http://www.w3.org/2009/xmlenc11#aes256-gcm";

    /// <summary>The identifier of AES-256-CBC.</summary>
    public const string Aes256Cbc = "http://www.w3.org/2001/04/xmlenc#aes256-cbc";

    private const string RsaOaep = "http://www.w3.org/2001/04/xmlenc#rsa-oaep-mgf1p";
    private const string ElementType = "http://www.w3.org/2001/04/xmlenc#Element";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    /// <summary>Puts an <c>EncryptedAssertion</c> in the place of the assertion.</summary>
    public static void Encrypt(XmlElement assertion, X509Certificate2 certificate, SamlEncryptionAlgorithm algorithm)
    {
        ArgumentNullException.ThrowIfNull(assertion);
        ArgumentNullException.ThrowIfNull(certificate);

        using var rsa = SamlAlgorithms.PublicKeyOf(certificate) ?? throw new SamlException("The encryption certificate needs an RSA key of at least 2048 bits.");
        var key = RandomNumberGenerator.GetBytes(32);
        var content = Encoding.UTF8.GetBytes(assertion.OuterXml);
        var cipher = algorithm == SamlEncryptionAlgorithm.Aes256Gcm ? EncryptGcm(key, content) : EncryptCbc(key, content);

        const string xenc = SamlConstants.Namespaces.Encryption;
        const string ds = SamlConstants.Namespaces.Signature;
        var encrypted = assertion.OwnerDocument.CreateElement("saml", "EncryptedAssertion", SamlConstants.Namespaces.Assertion);

        var data = encrypted.Append("xenc", "EncryptedData", xenc);
        data.SetAttribute("Type", ElementType);
        data.Append("xenc", "EncryptionMethod", xenc).SetAttribute("Algorithm", algorithm == SamlEncryptionAlgorithm.Aes256Gcm ? Aes256Gcm : Aes256Cbc);

        var encryptedKey = data.Append("ds", "KeyInfo", ds).Append("xenc", "EncryptedKey", xenc);
        var method = encryptedKey.Append("xenc", "EncryptionMethod", xenc);
        method.SetAttribute("Algorithm", RsaOaep);
        method.Append("ds", "DigestMethod", ds).SetAttribute("Algorithm", "http://www.w3.org/2000/09/xmldsig#sha1");
        encryptedKey.Append("ds", "KeyInfo", ds).Append("ds", "X509Data", ds).Append("ds", "X509Certificate", ds, Convert.ToBase64String(certificate.RawData));

        // The digest of OAEP with that identifier is SHA-1, and it does not need to resist collisions.
        encryptedKey.Append("xenc", "CipherData", xenc).Append("xenc", "CipherValue", xenc, Convert.ToBase64String(rsa.Encrypt(key, RSAEncryptionPadding.OaepSHA1)));
        data.Append("xenc", "CipherData", xenc).Append("xenc", "CipherValue", xenc, Convert.ToBase64String(cipher));

        assertion.ParentNode!.ReplaceChild(encrypted, assertion);
        CryptographicOperations.ZeroMemory(key);
    }

    // The nonce, the content and the tag, as XML Encryption 1.1 wants.
    private static byte[] EncryptGcm(byte[] key, byte[] content)
    {
        var result = new byte[NonceSize + content.Length + TagSize];
        RandomNumberGenerator.Fill(result.AsSpan(0, NonceSize));
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(result.AsSpan(0, NonceSize), content, result.AsSpan(NonceSize, content.Length), result.AsSpan(NonceSize + content.Length));
        return result;
    }

    // The initialization vector and the content.
    private static byte[] EncryptCbc(byte[] key, byte[] content)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return [.. aes.IV, .. aes.EncryptCbc(content, aes.IV)];
    }
}
