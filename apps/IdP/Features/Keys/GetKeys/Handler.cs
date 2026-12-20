// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetKeys;

/// <summary>The signing keys of automatic key management: ids, algorithms and schedule. The public parts are at the JWKS endpoint.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/keys")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .WithName("GetKeys")
            .WithTags("Keys");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var managed = (await request.Manager.GetManagedKeysAsync()).ToDictionary(k => k.Id, StringComparer.Ordinal);
        var keys = await request.Store.LoadKeysAsync();
        var issuer = await request.Issuer.GetCurrentAsync();
        return Results.Ok(new Response(
            issuer.TrimEnd('/') + "/.well-known/openid-configuration/jwks",
            [.. request.Options.Value.KeyManagement.SigningAlgorithms],
            [.. OidcServerConstants.SupportedSigningAlgorithms],
            keys.OrderByDescending(k => k.Created).Select(k => ResponseKey.From(k, managed.GetValueOrDefault(k.Id))).ToList()));
    }
}
