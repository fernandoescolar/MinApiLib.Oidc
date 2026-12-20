// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>A message for an application, ready to travel.</summary>
/// <param name="Xml">The message.</param>
/// <param name="Destination">Where it goes.</param>
/// <param name="IsResponse">Whether it is an answer, instead of a request.</param>
/// <param name="RelayState">What the application sent with its request, or what it expects with the message.</param>
public sealed record SamlOutgoingMessage(XmlElement Xml, string Destination, bool IsResponse, string? RelayState = null)
{
    /// <summary>Where it goes. Only a web address: with another scheme, such as <c>javascript:</c>, the page would run it.</summary>
    public string Destination { get; } = IsWebAddress(Destination) ? Destination : throw new SamlException("The destination is not a web address.");

    /// <summary>Whether it is an absolute address of HTTP or HTTPS.</summary>
    public static bool IsWebAddress(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private string Parameter => IsResponse ? "SAMLResponse" : "SAMLRequest";

    /// <summary>The address of the redirect, with the message and its signature in the query.</summary>
    public string ToRedirectUrl(X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        using var compressed = new MemoryStream();
        using (var deflate = new DeflateStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(Encoding.UTF8.GetBytes(Xml.OuterXml));
        }

        var query = $"{Parameter}={Uri.EscapeDataString(Convert.ToBase64String(compressed.ToArray()))}";
        if (!string.IsNullOrEmpty(RelayState))
        {
            query += $"&RelayState={Uri.EscapeDataString(RelayState)}";
        }

        query += $"&SigAlg={Uri.EscapeDataString(SamlAlgorithms.RsaSha256)}";
        using var key = SamlAlgorithms.PrivateKeyOf(certificate);
        var signature = key.SignData(Encoding.ASCII.GetBytes(query), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        return Destination + (Destination.Contains('?', StringComparison.Ordinal) ? "&" : "?") + query + $"&Signature={Uri.EscapeDataString(Convert.ToBase64String(signature))}";
    }

    /// <summary>The page that posts the message. Sign the XML before, with <see cref="SamlSignature.Sign"/>.</summary>
    public SamlPostPage ToPostPage() => new(Destination, Parameter, Convert.ToBase64String(Encoding.UTF8.GetBytes(Xml.OuterXml)), RelayState);
}
