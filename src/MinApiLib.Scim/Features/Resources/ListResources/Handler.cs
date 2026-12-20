// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Resources.ListResources;

/// <summary><c>GET /{resource}</c>: a filtered, sorted page of the resources (RFC 7644 section 3.4.2).</summary>
internal abstract record Handler<TProvider>(ScimResource Resource) : GetHandlerAsync<Request<TProvider>>(Resource.Path)
    where TProvider : class, IScimResourceProvider
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status400BadRequest, contentType: ScimConstants.MediaType)
            .WithName($"ScimList{Resource.Plural}")
            .WithTags(Resource.Tag);

    protected override async Task<IResult> HandleAsync(Request<TProvider> request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var parameters = new ScimSearchParameters(request.Filter, request.StartIndex, request.Count, request.SortBy, request.SortOrder, request.Attributes, request.ExcludedAttributes);
        var query = parameters.ToQuery(context.Options);
        var page = await request.Provider.SearchAsync(context, query, cancellationToken);
        var resources = page.Resources.Select(query.Attributes.Project).ToList();
        return ScimResults.Json(ScimJson.ListResponse(resources, page.Total, query.StartIndex, resources.Count));
    }
}
