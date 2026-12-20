// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// Successful response of the pushed authorization request endpoint (RFC 9126 section 2.2).
/// </summary>
internal class PushedAuthorizationResult : IEndpointResult
{
    public PushedAuthorizationResult(string requestUri, int expiresIn)
    {
        RequestUri = requestUri;
        ExpiresIn = expiresIn;
    }

    public string RequestUri { get; }

    public int ExpiresIn { get; }

    public Task ExecuteAsync(HttpContext context)
    {
        context.Response.SetNoCache();
        context.Response.StatusCode = (int)HttpStatusCode.Created;
        return context.Response.WriteJsonAsync(new ResultDto { request_uri = RequestUri, expires_in = ExpiresIn });
    }

    internal class ResultDto
    {
        public string request_uri { get; set; } = default!;
        public int expires_in { get; set; }
    }
}
