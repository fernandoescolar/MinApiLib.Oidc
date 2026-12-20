// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>What a client of SAML has besides the client itself, which has its name, its logo and how its users sign in.</summary>
public sealed class SamlApplicationDocument
{
    public string ClientId { get; set; } = default!;

    /// <summary>The name of the application in SAML, unique.</summary>
    public string EntityId { get; set; } = default!;

    /// <summary>Where the assertions can go. The first one is the default.</summary>
    public List<SamlConsumerService> ConsumerServices { get; set; } = [];

    /// <summary>Where the logout messages go, or null when the application has no single logout.</summary>
    public string? LogoutUrl { get; set; }

    /// <summary>Where the answers of a logout go, when it is another address.</summary>
    public string? LogoutResponseUrl { get; set; }

    public SamlBinding LogoutBinding { get; set; } = SamlBinding.Redirect;

    /// <summary>The certificates of the signatures of the application, in Base64.</summary>
    public List<string> SigningCertificates { get; set; } = [];

    public bool RequireSignedRequests { get; set; }

    /// <summary>The certificate to encrypt for the application, in Base64.</summary>
    public string? EncryptionCertificate { get; set; }

    public bool EncryptAssertions { get; set; }

    public SamlEncryptionAlgorithm EncryptionAlgorithm { get; set; } = SamlEncryptionAlgorithm.Aes256Gcm;

    /// <summary>Sign the whole response too. The assertion always is.</summary>
    public bool SignResponse { get; set; }

    public SamlUserId UserId { get; set; } = SamlUserId.Persistent;

    public List<SamlAttributeMapping> Attributes { get; set; } = [];

    /// <summary>Whether a sign-in can start here, with a link, and not only in the application.</summary>
    public bool AllowIdPInitiated { get; set; }

    /// <summary>What the application gets as the relay state when the sign-in starts here.</summary>
    public string? DefaultRelayState { get; set; }

    /// <summary>How many seconds the application has to use an assertion.</summary>
    public int AssertionLifetime { get; set; } = 300;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
