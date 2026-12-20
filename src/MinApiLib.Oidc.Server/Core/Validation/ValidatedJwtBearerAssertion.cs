// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Validation;

/// <summary>
/// The validated assertion of a JWT bearer token request (RFC 7523).
/// </summary>
public class ValidatedJwtBearerAssertion
{
    /// <summary>The trusted issuer that signed the assertion.</summary>
    public TrustedIssuer Issuer { get; set; } = default!;

    /// <summary>The claims of the assertion.</summary>
    public IReadOnlyCollection<Claim> Claims { get; set; } = [];
}
