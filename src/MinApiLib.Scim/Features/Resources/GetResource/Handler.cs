// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.GetResource;

/// <summary><c>GET /{resource}/{id}</c>: one resource, with the attributes the request asks for.</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : GetHandlerAsync<Request<TProvider>>(Resource.ItemPath)
    where TProvider : class, IScimResourceProvider
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status400BadRequest, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status404NotFound, contentType: ScimConstants.MediaType)
            .WithName($"ScimGet{Resource.Name}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var selection = new ScimAttributeSelection(request.Attributes, request.ExcludedAttributes);
        var resource = await request.Provider.GetAsync(context, request.Id, selection, cancellationToken);
        return resource == null
            ? ScimResults.NotFound(Resource.Name, request.Id)
            : ScimResults.Json(selection.Project(resource));
    }
}
