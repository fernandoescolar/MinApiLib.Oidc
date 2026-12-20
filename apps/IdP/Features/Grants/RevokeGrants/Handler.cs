// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RevokeGrants;

/// <summary>Revokes every grant of a user, a client, a session, or a combination of them.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/grants")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("RevokeGrants")
            .WithTags("Grants")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await request.Grants.RemoveAllAsync(new PersistedGrantFilter { SubjectId = request.SubjectId, ClientId = request.ClientId, SessionId = request.SessionId });
        var details = $"subject={request.SubjectId} client={request.ClientId} session={request.SessionId}";
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Grants revoked", details, request.SubjectId, clientId: request.ClientId);
        return Results.NoContent();
    }
}
