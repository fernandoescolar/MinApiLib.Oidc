// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.PatchResource;

/// <summary><c>PATCH /{resource}/{id}</c>: applies PATCH operations to a resource (RFC 7644 section 3.5.2).</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : PatchHandlerAsync<Request<TProvider>>(Resource.ItemPath)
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
            .WithName($"ScimPatch{Resource.Name}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A PATCH is the resource as it is, with the operations applied, replaced (RFC 7644 section 3.5.2).
        var context = await ScimContext.CreateAsync(request.HttpContext);
        var patch = await ScimResults.ReadBodyAsync(request.HttpContext, cancellationToken);
        var current = await request.Provider.GetAsync(context, request.Id, ScimAttributeSelection.All, cancellationToken);
        if (current == null)
        {
            return ScimResults.NotFound(Resource.Name, request.Id);
        }

        ScimPatch.Apply(current, patch, Resource.Schema);
        var replaced = await request.Provider.ReplaceAsync(context, request.Id, current, cancellationToken);
        return replaced == null
            ? ScimResults.NotFound(Resource.Name, request.Id)
            : ScimResults.Json(replaced);
    }
}
