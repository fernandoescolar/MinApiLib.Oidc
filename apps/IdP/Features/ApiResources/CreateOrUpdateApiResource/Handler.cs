// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateOrUpdateApiResource;

/// <summary>Saves the API resource with the name of the route, creating it when it does not exist. Its secrets are kept.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/api-resources/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .Produces(StatusCodes.Status201Created, contentType: "application/json")
            .ProducesValidationProblem()
            .WithName("CreateOrUpdateApiResource")
            .WithTags("ApiResources")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var resource = AdminJson.Read<ApiResource>(request.Body);
        if (resource == null)
        {
            return ApiErrors.Validation("Invalid API resource.");
        }

        resource.Name = name;
        var existing = await request.Db.ApiResources.Find(r => r.Name == name).FirstOrDefaultAsync(cancellationToken);
        resource.ApiSecrets = existing?.ApiSecrets ?? new HashSet<Secret>();
        await request.Db.UpsertAsync(resource, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, existing == null ? "API resource created" : "API resource updated", name);
        if (existing == null)
        {
            // There is no endpoint for a single API resource: the location is where it is saved and deleted.
            request.HttpContext.Response.Headers.Location = $"/api/admin/api-resources/{Uri.EscapeDataString(name)}";
        }

        return Results.Json(AdminJson.With(resource, resource.ApiSecrets), AdminJson.Options, statusCode: existing == null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }
}
