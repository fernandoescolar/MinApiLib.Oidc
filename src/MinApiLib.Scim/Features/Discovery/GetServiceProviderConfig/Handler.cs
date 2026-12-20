// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.GetServiceProviderConfig;

internal sealed record Handler() : GetHandlerAsync<Request>(ScimConstants.Path + "/ServiceProviderConfig")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .AsScimEndpoint()
            .Produces(StatusCodes.Status200OK, contentType: ScimConstants.MediaType)
            .WithName("ScimGetServiceProviderConfig")
            .WithTags("SCIM Discovery");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = await ScimContext.CreateAsync(request.HttpContext);
        return ScimResults.Json(ServiceProviderConfig.Create(context.BaseUrl, context.Options));
    }
}
