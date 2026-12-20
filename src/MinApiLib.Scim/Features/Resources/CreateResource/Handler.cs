// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.CreateResource;

/// <summary><c>POST /{resource}</c>: creates a resource (RFC 7644 section 3.3).</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : PostHandlerAsync<Request<TProvider>>(Resource.Path)
    where TProvider : class, IScimResourceProvider
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status201Created, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status400BadRequest, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status409Conflict, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status415UnsupportedMediaType, contentType: ScimConstants.MediaType)
            .WithName($"ScimCreate{Resource.Name}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var body = await ScimResults.ReadBodyAsync(request.HttpContext, cancellationToken);
        var created = await request.Provider.CreateAsync(context, body, cancellationToken);
        var id = created.GetString("id") ?? throw new InvalidOperationException($"The provider returned a {Resource.Name} without id.");
        return ScimResults.Json(created, StatusCodes.Status201Created, context.Location(Resource.Endpoint, id));
    }
}
