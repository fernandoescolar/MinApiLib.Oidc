// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.ReplaceResource;

/// <summary><c>PUT /{resource}/{id}</c>: replaces a resource (RFC 7644 section 3.5.1).</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : PutHandlerAsync<Request<TProvider>>(Resource.ItemPath)
    where TProvider : class, IScimResourceProvider
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status400BadRequest, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status404NotFound, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status409Conflict, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status415UnsupportedMediaType, contentType: ScimConstants.MediaType)
            .WithName($"ScimReplace{Resource.Name}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var body = await ScimResults.ReadBodyAsync(request.HttpContext, cancellationToken);
        var replaced = await request.Provider.ReplaceAsync(context, request.Id, body, cancellationToken);
        return replaced == null
            ? ScimResults.NotFound(Resource.Name, request.Id)
            : ScimResults.Json(replaced);
    }
}
