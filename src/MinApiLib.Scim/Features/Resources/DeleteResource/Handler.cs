// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.DeleteResource;

/// <summary><c>DELETE /{resource}/{id}</c>: deletes a resource (RFC 7644 section 3.6).</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : DeleteHandlerAsync<Request<TProvider>>(Resource.ItemPath)
    where TProvider : class, IScimResourceProvider
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound, contentType: ScimConstants.MediaType)
            .WithName($"ScimDelete{Resource.Name}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        return await request.Provider.DeleteAsync(context, request.Id, cancellationToken)
            ? Results.NoContent()
            : ScimResults.NotFound(Resource.Name, request.Id);
    }
}
