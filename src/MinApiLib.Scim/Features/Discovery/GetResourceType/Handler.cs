// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.GetResourceType;

internal sealed record Handler() : GetHandlerAsync<Request>(ScimConstants.Path + "/ResourceTypes/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status404NotFound, contentType: ScimConstants.MediaType)
            .WithName("ScimGetResourceType")
            .WithTags("SCIM Discovery");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var type = context.Options.ResourceTypes
            .Select(build => build(context.BaseUrl))
            .FirstOrDefault(t => t.GetString("id")?.Equals(request.Id, StringComparison.OrdinalIgnoreCase) == true);
        return type == null ? ScimResults.NotFound("ResourceType", request.Id) : ScimResults.Json(type);
    }
}
