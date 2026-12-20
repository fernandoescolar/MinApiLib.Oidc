// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.SearchResources;

/// <summary><c>POST /{resource}/.search</c>: the same search, with the parameters in the body (RFC 7644 section 3.4.3).</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : PostHandlerAsync<Request<TProvider>>(Resource.SearchPath)
    where TProvider : class, IScimResourceProvider
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status400BadRequest, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status415UnsupportedMediaType, contentType: ScimConstants.MediaType)
            .WithName($"ScimSearch{Resource.Plural}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var body = await ScimResults.ReadBodyAsync(request.HttpContext, cancellationToken);
        var query = ScimSearchParameters.From(body).ToQuery(context.Options);
        var page = await request.Provider.SearchAsync(context, query, cancellationToken);
        var resources = page.Resources.Select(query.Attributes.Project).ToList();
        return ScimResults.Json(ScimJson.ListResponse(resources, page.Total, query.StartIndex, resources.Count));
    }
}
