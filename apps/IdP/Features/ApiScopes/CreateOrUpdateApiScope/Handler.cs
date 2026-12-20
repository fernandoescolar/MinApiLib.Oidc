// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateOrUpdateApiScope;

/// <summary>Saves the API scope with the name of the route, creating it when it does not exist.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/api-scopes/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<ApiScope>()
            .Produces<ApiScope>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .WithName("CreateOrUpdateApiScope")
            .WithTags("ApiScopes")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var scope = AdminJson.Read<ApiScope>(request.Body);
        if (scope == null)
        {
            return ApiErrors.Validation("Invalid API scope.");
        }

        scope.Name = name;
        var created = !await request.Db.ApiScopes.Find(s => s.Name == name).AnyAsync(cancellationToken);
        await request.Db.UpsertAsync(scope, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, created ? "API scope created" : "API scope updated", name);
        if (created)
        {
            // There is no endpoint for a single API scope: the location is where it is saved and deleted.
            request.HttpContext.Response.Headers.Location = $"/api/admin/api-scopes/{Uri.EscapeDataString(name)}";
        }

        return Results.Json(scope, AdminJson.Options, statusCode: created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }
}
