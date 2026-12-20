// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RotateKey;

/// <summary>
/// Changes the key that signs for an algorithm without waiting for its time. The new one signs in a minute, when every
/// instance publishes it, and the old one stays published, so the tokens it signed are still valid.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/keys/rotate")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .WithName("RotateKey")
            .WithTags("Keys");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var algorithm = request.Body.Algorithm ?? string.Empty;
        try
        {
            await request.Manager.RotateAsync(algorithm);
        }
        catch (ArgumentException)
        {
            return ApiErrors.Validation("This server does not sign with that algorithm.", "algorithm");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "Signing key rotated", algorithm);
        return Results.NoContent();
    }
}
