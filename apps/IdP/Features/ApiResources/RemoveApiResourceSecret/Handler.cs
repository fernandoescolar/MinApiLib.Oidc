// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RemoveApiResourceSecret;

/// <summary>Removes a secret of an API resource, identified by its fingerprint.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/api-resources/{name}/secrets/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RemoveApiResourceSecret")
            .WithTags("ApiResources");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var id = request.Id;
        var resource = await request.Db.ApiResources.Find(r => r.Name == name).FirstOrDefaultAsync(cancellationToken);
        var secret = resource?.ApiSecrets.FirstOrDefault(s => Secrets.Fingerprint(s) == id);
        if (resource == null || secret == null)
        {
            return Results.NotFound();
        }

        resource.ApiSecrets.Remove(secret);
        await request.Db.UpsertAsync(resource, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "API resource secret removed", $"{name}: {id}");
        return Results.NoContent();
    }
}
