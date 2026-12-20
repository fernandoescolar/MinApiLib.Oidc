// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Http;

/// <summary>
/// The endpoint filter of every SCIM endpoint: authenticates the request with the <see cref="IScimAuthenticator"/>
/// (401 as a SCIM error otherwise) and turns a <see cref="ScimException"/> from the endpoint or the provider into its response.
/// </summary>
internal sealed class ScimEndpointFilter : IEndpointFilter
{
    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var http = context.HttpContext;
        var authenticator = http.RequestServices.GetRequiredService<IScimAuthenticator>();
        var principal = await authenticator.AuthenticateAsync(http);
        if (principal == null)
        {
            http.Response.Headers.WWWAuthenticate = "Bearer realm=\"scim\"";
            return ScimResults.Error(StatusCodes.Status401Unauthorized, "A valid bearer token is required.");
        }

        http.User = principal;
        try
        {
            return await next(context);
        }
        catch (ScimException ex)
        {
            return ScimResults.Error(ex.Status, ex.Message, ex.ScimType);
        }
    }
}
