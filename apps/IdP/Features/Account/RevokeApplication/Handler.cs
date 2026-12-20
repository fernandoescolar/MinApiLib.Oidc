// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RevokeApplication;

/// <summary>Takes back the access the user gave to a client. It answers the same when there was none.</summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/account/applications/{clientId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("RevokeApplication")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await request.Interaction.RevokeUserConsentAsync(request.ClientId);
        var user = request.HttpContext.User;
        var sub = user.GetSubjectId();
        await request.Events.RaiseAsync(new AuditEvent("Application access revoked", sub, user.FindFirst(JwtClaimTypes.PreferredUserName)?.Value, sub, request.ClientId, clientId: request.ClientId));
        return Results.NoContent();
    }
}
