// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Security;

/// <summary>Signs the elements of SAML, and checks the signatures of others.</summary>
public static class SamlSignature
{
    /// <summary>
    /// Signs an element with its <c>ID</c>: RSA with SHA-256, with the signature inside, after the issuer, where the schema wants it.
    /// </summary>
    public static void Sign(XmlElement element, X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(certificate);

        using var key = SamlAlgorithms.PrivateKeyOf(certificate);
        var signed = new ElementSignedXml(element) { SigningKey = key };
        signed.SignedInfo!.CanonicalizationMethod = SamlAlgorithms.ExclusiveCanonicalization;
        signed.SignedInfo.SignatureMethod = SamlAlgorithms.RsaSha256;

        var reference = new Reference("#" + element.RequiredAttribute("ID")) { DigestMethod = SamlAlgorithms.Sha256 };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.AddTransform(new XmlDsigExcC14NTransform());
        signed.AddReference(reference);

        signed.KeyInfo = new KeyInfo();
        signed.KeyInfo.AddClause(new KeyInfoX509Data(certificate));
        signed.ComputeSignature();

        var signature = element.OwnerDocument.ImportNode(signed.GetXml(), deep: true);
        var issuer = element.Child("Issuer", SamlConstants.Namespaces.Assertion);
        if (issuer != null)
        {
            element.InsertAfter(signature, issuer);
        }
        else
        {
            element.PrependChild(signature);
        }
    }

    /// <summary>Whether the element has a signature of its own.</summary>
    public static bool IsSigned(XmlElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.Children("Signature", SamlConstants.Namespaces.Signature).Any();
    }

    /// <summary>
    /// Whether the whole element is signed by one of the certificates. The signature must be of that element and of nothing else,
    /// and the key is always one of the given: never the one that the signature brings.
    /// </summary>
    public static bool IsValid(XmlElement element, IEnumerable<X509Certificate2> certificates)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(certificates);

        var signatures = element.Children("Signature", SamlConstants.Namespaces.Signature).Take(2).ToList();
        if (signatures.Count != 1 || !HasItsOwnId(element))
        {
            return false;
        }

        try
        {
            var signed = new ElementSignedXml(element);
            signed.LoadXml(signatures[0]);
            return IsOfElement(signed, element) && certificates.Any(certificate => IsSignedBy(signed, certificate));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or XmlException)
        {
            return false;
        }
    }

    private static bool IsSignedBy(SignedXml signed, X509Certificate2 certificate)
    {
        using var key = SamlAlgorithms.PublicKeyOf(certificate);
        return key != null && signed.CheckSignature(key);
    }

    // With two elements with the same identifier, the one that was checked may not be the one that another program reads.
    private static bool HasItsOwnId(XmlElement element)
    {
        var id = element.GetAttribute("ID");
        return id.Length > 0
            && element.OwnerDocument.GetElementsByTagName("*").OfType<XmlElement>()
                .Count(other => other.Attributes.OfType<XmlAttribute>().Any(a => a.LocalName.Equals("id", StringComparison.OrdinalIgnoreCase) && a.Value == id)) == 1;
    }

    private static bool IsOfElement(SignedXml signed, XmlElement element)
    {
        var info = signed.SignedInfo;
        if (info == null || info.References.Count != 1 || SamlAlgorithms.HashOf(info.SignatureMethod) == null
            || info.CanonicalizationMethod is not (SamlAlgorithms.ExclusiveCanonicalization or SamlAlgorithms.ExclusiveCanonicalization + "WithComments")
            || signed.Signature.ObjectList.Count != 0)
        {
            return false;
        }

        var reference = (Reference)info.References[0]!;
        return reference.Uri == "#" + element.GetAttribute("ID")
            && SamlAlgorithms.IsDigest(reference.DigestMethod)
            && reference.TransformChain.Count <= 2
            && Enumerable.Range(0, reference.TransformChain.Count).All(i => SamlAlgorithms.IsTransform(reference.TransformChain[i].Algorithm));
    }
}
