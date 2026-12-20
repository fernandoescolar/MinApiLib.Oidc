// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// Validation result for authorize requests
/// </summary>
public class AuthorizeRequestValidationResult : ValidationResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuthorizeRequestValidationResult"/> class.
    /// </summary>
    /// <param name="request">The request.</param>
    public AuthorizeRequestValidationResult(ValidatedAuthorizeRequest request)
    {
        ValidatedRequest = request;
        IsError = false;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthorizeRequestValidationResult" /> class.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="error">The error.</param>
    /// <param name="errorDescription">The error description.</param>
    public AuthorizeRequestValidationResult(ValidatedAuthorizeRequest request, string? error, string? errorDescription = null)
    {
        ValidatedRequest = request;
        IsError = true;
        Error = error;
        ErrorDescription = errorDescription;
    }

    /// <summary>
    /// Gets or sets the validated request.
    /// </summary>
    /// <value>
    /// The validated request.
    /// </value>
    public ValidatedAuthorizeRequest ValidatedRequest { get; }
}
