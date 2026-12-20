// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.ListResourceTypes;

internal sealed record Handler() : GetHandlerAsync<Request>(ScimConstants.Path + "/ResourceTypes")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .WithName("ScimListResourceTypes")
            .WithTags("SCIM Discovery");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var types = context.Options.ResourceTypes.Select(build => (JsonNode)build(context.BaseUrl)).ToList();
        return ScimResults.Json(ScimJson.ListResponse(types, types.Count, 1, types.Count));
    }
}
