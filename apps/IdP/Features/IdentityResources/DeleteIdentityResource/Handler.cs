// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteIdentityResource;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/identity-resources/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteIdentityResource")
            .WithTags("IdentityResources");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        if (name == OidcConstants.StandardScopes.OpenId)
        {
            return ApiErrors.Validation("The openid scope is required by OpenID Connect.");
        }

        var result = await request.Db.IdentityResources.DeleteOneAsync(r => r.Name == name, cancellationToken);
        if (result.DeletedCount == 0)
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Identity resource deleted", name);
        return Results.NoContent();
    }
}
