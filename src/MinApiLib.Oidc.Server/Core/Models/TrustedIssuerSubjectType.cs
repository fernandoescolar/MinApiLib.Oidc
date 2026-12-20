// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Models;

/// <summary>
/// What the <c>sub</c> of an assertion of a <see cref="TrustedIssuer"/> is.
/// </summary>
/// <remarks>
/// There is no e-mail option on purpose: e-mail addresses can be repeated or unverified, so an issuer could reach the
/// account of somebody else.
/// </remarks>
public enum TrustedIssuerSubjectType
{
    /// <summary>The subject id of the user in this server.</summary>
    SubjectId,

    /// <summary>The user name.</summary>
    UserName,

    /// <summary>The key of an external login of the user, with <see cref="TrustedIssuer.ExternalLoginProvider"/>.</summary>
    ExternalLogin
}
