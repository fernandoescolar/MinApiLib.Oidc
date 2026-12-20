// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>The answer to a <see cref="SamlAuthnRequest"/>, or what starts a session without one.</summary>
public sealed record SamlResponse
{
    /// <summary>Its identifier.</summary>
    public string Id { get; init; } = SamlXml.NewId();

    /// <summary>The entity identifier of the identity provider.</summary>
    public required string Issuer { get; init; }

    /// <summary>The registered address of the application that receives it.</summary>
    public required string Destination { get; init; }

    /// <summary>The identifier of the request, or <c>null</c> when there was none.</summary>
    public string? InResponseTo { get; init; }

    /// <summary>When it is written.</summary>
    public required DateTimeOffset IssueInstant { get; init; }

    /// <summary>How it went.</summary>
    public SamlStatus Status { get; init; } = SamlStatus.Success;

    /// <summary>The user. <c>null</c> when it did not go well.</summary>
    public SamlAssertion? Assertion { get; init; }

    /// <summary>The XML: the assertion signed, then encrypted, and the response signed when the options say it or when there is nothing else to sign.</summary>
    public XmlElement ToXml(SamlResponseOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (Status.IsSuccess != (Assertion != null))
        {
            throw new InvalidOperationException("A successful response has an assertion, and only a successful one.");
        }

        var response = SamlXml.NewMessage("Response", Id, IssueInstant, Issuer, Destination, InResponseTo);
        Status.AppendTo(response);

        var assertion = Assertion?.AppendTo(response, Issuer, Destination, InResponseTo, IssueInstant);
        if (assertion != null)
        {
            SamlSignature.Sign(assertion, options.SigningCertificate);
            if (options.EncryptionCertificate != null)
            {
                SamlEncryption.Encrypt(assertion, options.EncryptionCertificate, options.EncryptionAlgorithm);
            }
        }

        // CBC does not notice changes, so the signature has to be outside too.
        var needsSignature = assertion == null || (options.EncryptionCertificate != null && options.EncryptionAlgorithm == SamlEncryptionAlgorithm.Aes256Cbc);
        if (options.SignResponse || needsSignature)
        {
            SamlSignature.Sign(response, options.SigningCertificate);
        }

        return response;
    }
}
