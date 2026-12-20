// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// Error response of the pushed authorization request endpoint (RFC 9126 section 2.3).
/// </summary>
internal class PushedAuthorizationErrorResult : IEndpointResult
{
    public PushedAuthorizationErrorResult(HttpStatusCode statusCode, string error, string? errorDescription)
    {
        StatusCode = statusCode;
        Error = error;
        ErrorDescription = errorDescription;
    }

    public HttpStatusCode StatusCode { get; }

    public string Error { get; }

    public string? ErrorDescription { get; }

    public Task ExecuteAsync(HttpContext context)
    {
        context.Response.SetNoCache();
        ClientAuthenticationChallenge.SetStatusCode(context, Error, StatusCode);
        return context.Response.WriteJsonAsync(new ErrorDto { error = Error, error_description = ErrorDescription });
    }

    internal class ErrorDto
    {
        public string error { get; set; } = default!;
        public string? error_description { get; set; }
    }
}
