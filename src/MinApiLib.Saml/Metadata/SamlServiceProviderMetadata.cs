// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Metadata;

/// <summary>What the metadata of an application says.</summary>
public sealed record SamlServiceProviderMetadata
{
    /// <summary>The entity identifier.</summary>
    public required string EntityId { get; init; }

    /// <summary>The addresses that receive assertions, with the POST binding.</summary>
    public IReadOnlyList<SamlEndpoint> AssertionConsumerServices { get; init; } = [];

    /// <summary>The addresses that receive logout messages.</summary>
    public IReadOnlyList<SamlEndpoint> SingleLogoutServices { get; init; } = [];

    /// <summary>The certificates of the signatures of the application.</summary>
    public IReadOnlyList<X509Certificate2> SigningCertificates { get; init; } = [];

    /// <summary>The certificates to encrypt for the application.</summary>
    public IReadOnlyList<X509Certificate2> EncryptionCertificates { get; init; } = [];

    /// <summary>The identifiers of the encryption algorithms it knows. Empty when it does not say.</summary>
    public IReadOnlyList<string> EncryptionMethods { get; init; } = [];

    /// <summary>The formats of the identifier of the user it wants, the best first.</summary>
    public IReadOnlyList<string> NameIdFormats { get; init; } = [];

    /// <summary>Whether the application signs its requests.</summary>
    public bool SignsRequests { get; init; }

    /// <summary>Reads the metadata. Its signature is not checked: whoever registers the application decides whether to trust it.</summary>
    /// <exception cref="SamlException">It is not the metadata of one application.</exception>
    public static SamlServiceProviderMetadata Read(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);

        const string md = SamlConstants.Namespaces.Metadata;
        var root = SamlXml.Load(xml.TrimStart('\uFEFF', ' ', '\r', '\n', '\t')).DocumentElement!;
        var entities = (root.Is("EntitiesDescriptor", md) ? root.GetElementsByTagName("EntityDescriptor", md).OfType<XmlElement>() : [root])
            .Where(entity => entity.Is("EntityDescriptor", md) && entity.Children("SPSSODescriptor", md).Any())
            .Take(2)
            .ToList();

        if (entities.Count != 1)
        {
            throw new SamlException(entities.Count == 0 ? "The metadata is not of an application (it has no SPSSODescriptor)." : "The metadata is of more than one application.");
        }

        var application = entities[0].Children("SPSSODescriptor", md).First();
        var keys = application.Children("KeyDescriptor", md).ToList();

        return new()
        {
            EntityId = entities[0].RequiredAttribute("entityID"),
            AssertionConsumerServices = ReadEndpoints(application, "AssertionConsumerService").Where(e => e.Binding == SamlBinding.Post).ToList(),
            SingleLogoutServices = ReadEndpoints(application, "SingleLogoutService").ToList(),
            SigningCertificates = keys.Where(k => k.Attribute("use") is null or "signing").SelectMany(ReadCertificates).ToList(),
            EncryptionCertificates = keys.Where(k => k.Attribute("use") is null or "encryption").SelectMany(ReadCertificates).ToList(),
            EncryptionMethods = keys.Where(k => k.Attribute("use") is null or "encryption").SelectMany(k => k.Children("EncryptionMethod", md)).Select(m => m.GetAttribute("Algorithm")).Distinct().ToList(),
            NameIdFormats = application.Children("NameIDFormat", md).Select(f => f.InnerText.Trim()).ToList(),
            SignsRequests = application.BooleanAttribute("AuthnRequestsSigned")
        };
    }

    private static IEnumerable<SamlEndpoint> ReadEndpoints(XmlElement application, string name)
    {
        foreach (var element in application.Children(name, SamlConstants.Namespaces.Metadata))
        {
            SamlBinding? binding = element.Attribute("Binding") switch
            {
                SamlConstants.Bindings.Post => SamlBinding.Post,
                SamlConstants.Bindings.Redirect => SamlBinding.Redirect,
                _ => null
            };

            if (binding != null)
            {
                _ = ushort.TryParse(element.Attribute("index"), System.Globalization.CultureInfo.InvariantCulture, out var index);
                yield return new(element.RequiredAttribute("Location").Trim(), binding.Value, index, element.BooleanAttribute("isDefault"), element.Attribute("ResponseLocation")?.Trim());
            }
        }
    }

    private static IEnumerable<X509Certificate2> ReadCertificates(XmlElement key)
    {
        foreach (var certificate in key.GetElementsByTagName("X509Certificate", SamlConstants.Namespaces.Signature).OfType<XmlElement>())
        {
            X509Certificate2 read;
            try
            {
                read = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(certificate.InnerText));
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException)
            {
                throw new SamlException("The metadata has a certificate that cannot be read.", ex);
            }

            yield return read;
        }
    }
}
