// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Models;

/// <summary>
/// A token issuer whose JWTs this server accepts as authorization grants (<c>jwt-bearer</c>, RFC 7523 section 2.1).
/// </summary>
/// <remarks>
/// Trusting an issuer lets it obtain access tokens for any user its assertions name, within the clients and scopes
/// allowed here. Its keys come from <see cref="JsonWebKeySet"/> or, without one, from <see cref="JwksUri"/>.
/// </remarks>
public class TrustedIssuer
{
    /// <summary>The issuer identifier: the <c>iss</c> of its assertions, compared exactly.</summary>
    public string Issuer { get; set; } = default!;

    /// <summary>A name for people.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Whether its assertions are accepted. Defaults to <see langword="true"/>.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The HTTPS URL of its JSON Web Key Set. The keys are cached and read again when an unknown key signs.</summary>
    public string? JwksUri { get; set; }

    /// <summary>Its JSON Web Key Set, as JSON. It takes precedence over <see cref="JwksUri"/>.</summary>
    public string? JsonWebKeySet { get; set; }

    /// <summary>The signing algorithms accepted. Empty accepts <see cref="OidcServerConstants.SupportedSigningAlgorithms"/>.</summary>
    public ICollection<string> AllowedSigningAlgorithms { get; set; } = new HashSet<string>();

    /// <summary>The clients that can present its assertions. Empty allows every client with the grant type.</summary>
    public ICollection<string> AllowedClients { get; set; } = new HashSet<string>();

    /// <summary>The scopes its assertions can obtain, of those the client is allowed. Empty does not limit them.</summary>
    public ICollection<string> AllowedScopes { get; set; } = new HashSet<string>();

    /// <summary>How the <c>sub</c> of an assertion names a user. Defaults to the subject id of this server.</summary>
    public TrustedIssuerSubjectType SubjectType { get; set; } = TrustedIssuerSubjectType.SubjectId;

    /// <summary>
    /// The login provider that <c>sub</c> belongs to, with <see cref="TrustedIssuerSubjectType.ExternalLogin"/>.
    /// </summary>
    public string? ExternalLoginProvider { get; set; }
}
