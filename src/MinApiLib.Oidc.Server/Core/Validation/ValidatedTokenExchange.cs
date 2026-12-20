// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Validation;

/// <summary>
/// The validated token exchange parameters of a token request (RFC 8693).
/// </summary>
public class ValidatedTokenExchange
{
    /// <summary>
    /// The <c>subject_token_type</c> of the request.
    /// </summary>
    public string SubjectTokenType { get; set; } = default!;

    /// <summary>
    /// The claims of the validated subject token.
    /// </summary>
    public IReadOnlyCollection<Claim> SubjectTokenClaims { get; set; } = [];

    /// <summary>
    /// The <c>actor_token_type</c> of the request, or <c>null</c> when it had no actor token.
    /// </summary>
    public string? ActorTokenType { get; set; }

    /// <summary>
    /// The claims of the validated actor token, or <c>null</c> when the request had no actor token.
    /// </summary>
    public IReadOnlyCollection<Claim>? ActorTokenClaims { get; set; }

    /// <summary>
    /// The <c>requested_token_type</c> of the request, after defaulting to an access token.
    /// </summary>
    public string RequestedTokenType { get; set; } = OidcConstants.TokenTypeIdentifiers.AccessToken;

    /// <summary>
    /// The <c>audience</c> values of the request.
    /// </summary>
    public IReadOnlyList<string> Audiences { get; set; } = [];

    /// <summary>
    /// The value of the <c>act</c> claim of the issued token (RFC 8693 section 4.1), or <c>null</c> for an
    /// impersonation request without actor token. The members identify the actor; a nested <c>act</c> keeps the
    /// previous actors of the subject token.
    /// </summary>
    public JsonObject? Actor { get; set; }
}
