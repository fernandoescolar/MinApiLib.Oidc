// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.GetSchema;

internal sealed record Handler() : GetHandlerAsync<Request>(ScimConstants.Path + "/Schemas/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .Produces(StatusCodes.Status404NotFound, contentType: ScimConstants.MediaType)
            .WithName("ScimGetSchema")
            .WithTags("SCIM Discovery");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        var schema = context.Options.Schemas
            .Select(build => build(context.BaseUrl))
            .FirstOrDefault(s => s.GetString("id")?.Equals(request.Id, StringComparison.OrdinalIgnoreCase) == true);
        return schema == null ? ScimResults.NotFound("Schema", request.Id) : ScimResults.Json(schema);
    }
}
