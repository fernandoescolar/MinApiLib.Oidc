// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateOrUpdateIdentityResource;

/// <summary>Saves the identity resource with the name of the route, creating it when it does not exist.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/identity-resources/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IdentityResource>()
            .Produces<IdentityResource>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .WithName("CreateOrUpdateIdentityResource")
            .WithTags("IdentityResources")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var resource = AdminJson.Read<IdentityResource>(request.Body);
        if (resource == null)
        {
            return ApiErrors.Validation("Invalid identity resource.");
        }

        resource.Name = name;
        var created = !await request.Db.IdentityResources.Find(r => r.Name == name).AnyAsync(cancellationToken);
        await request.Db.UpsertAsync(resource, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, created ? "Identity resource created" : "Identity resource updated", name);
        if (created)
        {
            // There is no endpoint for a single identity resource: the location is where it is saved and deleted.
            request.HttpContext.Response.Headers.Location = $"/api/admin/identity-resources/{Uri.EscapeDataString(name)}";
        }

        return Results.Json(resource, AdminJson.Options, statusCode: created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }
}
