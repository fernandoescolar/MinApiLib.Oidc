// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RevokeKey;

/// <summary>
/// Deletes a signing key that somebody else may have. The tokens it signed stop being valid here at once, and in the
/// applications and APIs when they read the key set again. Another key signs from now on.
/// </summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/keys/{keyId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RevokeKey")
            .WithTags("Keys");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await request.Manager.RevokeAsync(request.KeyId))
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Signing key revoked", request.KeyId);
        return Results.NoContent();
    }
}
