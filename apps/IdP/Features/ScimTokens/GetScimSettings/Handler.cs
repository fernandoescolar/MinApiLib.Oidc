// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetScimSettings;

/// <summary>What a provisioning system needs: the SCIM endpoint, and the tokens it can authenticate with (never their values).</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/scim")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .WithName("GetScimSettings")
            .WithTags("ScimTokens");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var tokens = await request.Db.ScimTokens.Find(FilterDefinition<ScimTokenDocument>.Empty).SortByDescending(t => t.CreatedAt).ToListAsync(cancellationToken);
        var baseUrl = await request.Options.Value.GetBaseUrlAsync(request.HttpContext);
        return Results.Ok(new Response(baseUrl, tokens.Select(t => (ResponseToken)t).ToList()));
    }
}
