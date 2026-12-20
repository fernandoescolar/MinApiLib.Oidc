// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Metadata;

/// <summary>What the applications need to know of the identity provider.</summary>
public sealed record SamlIdentityProviderMetadata
{
    /// <summary>The entity identifier.</summary>
    public required string EntityId { get; init; }

    /// <summary>The address that receives the requests to sign in, with both bindings.</summary>
    public required string SingleSignOnUrl { get; init; }

    /// <summary>The address that receives the logout messages, with both bindings.</summary>
    public string? SingleLogoutUrl { get; init; }

    /// <summary>The certificates of the signatures: the one in use and, while they change, the next one.</summary>
    public required IReadOnlyList<X509Certificate2> SigningCertificates { get; init; }

    /// <summary>The formats it knows for the identifier of the user.</summary>
    public IReadOnlyList<string> NameIdFormats { get; init; } = [];

    /// <summary>The document.</summary>
    public string ToXml()
    {
        const string md = SamlConstants.Namespaces.Metadata;
        const string ds = SamlConstants.Namespaces.Signature;
        var document = SamlXml.NewDocument();
        var entity = document.CreateElement("md", "EntityDescriptor", md);
        document.AppendChild(entity);
        entity.SetAttribute("entityID", EntityId);

        var provider = entity.Append("md", "IDPSSODescriptor", md);
        provider.SetAttribute("protocolSupportEnumeration", SamlConstants.Namespaces.Protocol);
        provider.SetAttribute("WantAuthnRequestsSigned", "false");

        foreach (var certificate in SigningCertificates)
        {
            var key = provider.Append("md", "KeyDescriptor", md);
            key.SetAttribute("use", "signing");
            key.Append("ds", "KeyInfo", ds).Append("ds", "X509Data", ds).Append("ds", "X509Certificate", ds, Convert.ToBase64String(certificate.RawData));
        }

        if (SingleLogoutUrl != null)
        {
            AppendEndpoints(provider, "SingleLogoutService", SingleLogoutUrl);
        }

        foreach (var format in NameIdFormats)
        {
            provider.Append("md", "NameIDFormat", md, format);
        }

        AppendEndpoints(provider, "SingleSignOnService", SingleSignOnUrl);
        return document.OuterXml;
    }

    private static void AppendEndpoints(XmlElement provider, string name, string url)
    {
        foreach (var binding in new[] { SamlConstants.Bindings.Redirect, SamlConstants.Bindings.Post })
        {
            var endpoint = provider.Append("md", name, SamlConstants.Namespaces.Metadata);
            endpoint.SetAttribute("Binding", binding);
            endpoint.SetAttribute("Location", url);
        }
    }
}
