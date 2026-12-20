// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddApiResourceSecret;

/// <summary>Adds a secret to an API resource (for introspection), shown once.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/api-resources/{name}/secrets")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("AddApiResourceSecret")
            .WithTags("ApiResources");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        var resource = await request.Db.ApiResources.Find(r => r.Name == name).FirstOrDefaultAsync(cancellationToken);
        if (resource == null)
        {
            return Results.NotFound();
        }

        var body = request.Body;
        var (clear, stored) = string.IsNullOrEmpty(body.Value)
            ? Secrets.Generate(body.Description, body.Expiration)
            : (body.Value, Secrets.Hashed(body.Value, body.Description, body.Expiration));

        resource.ApiSecrets.Add(stored);
        await request.Db.UpsertAsync(resource, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "API resource secret added", $"{name}: {Secrets.Fingerprint(stored)}");
        return Results.Ok(new Response(stored, clear));
    }
}
