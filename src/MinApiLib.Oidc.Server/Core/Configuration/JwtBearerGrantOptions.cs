// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Configuration;

/// <summary>
/// Options of the JWT bearer authorization grant (<c>urn:ietf:params:oauth:grant-type:jwt-bearer</c>, RFC 7523).
/// </summary>
public class JwtBearerGrantOptions
{
    /// <summary>
    /// Enables the grant at the token endpoint and lists it in the discovery document. A client still needs
    /// <see cref="GrantType.JwtBearer"/> in its <see cref="Client.AllowedGrantTypes"/>, and the issuer of the assertion
    /// must be a <see cref="TrustedIssuer"/>. Defaults to <c>false</c>; an extension grant registered for this grant type
    /// is used while it is disabled.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// How far in the future an assertion can expire. Longer-lived assertions are refused. Defaults to one hour.
    /// </summary>
    public TimeSpan MaximumAssertionLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Requires a <c>jti</c> in the assertion, which is then accepted once. Without it an assertion can be presented
    /// again until it expires; a <c>jti</c> that is present is always checked. Defaults to <c>true</c>.
    /// </summary>
    public bool RequireJwtId { get; set; } = true;

    /// <summary>The clock difference tolerated with the issuer. Defaults to one minute.</summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(1);
}
