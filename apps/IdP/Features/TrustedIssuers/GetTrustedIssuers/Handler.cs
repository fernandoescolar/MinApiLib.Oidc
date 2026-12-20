// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetTrustedIssuers;

/// <summary>The issuers whose JWTs are accepted as grants (RFC 7523): the server's models, as JSON.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/trusted-issuers")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<IEnumerable<TrustedIssuer>>()
            .WithName("GetTrustedIssuers")
            .WithTags("TrustedIssuers");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var issuers = await request.Db.TrustedIssuers.Find(FilterDefinition<TrustedIssuer>.Empty).SortBy(i => i.Issuer).ToListAsync(cancellationToken);
        return Results.Json(issuers, AdminJson.Options);
    }
}
