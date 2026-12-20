// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateScimToken;

/// <summary>Creates a token for a provisioning system. Only its hash is stored: the value is in this answer, once.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/scim/tokens")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>(StatusCodes.Status201Created)
            .WithName("CreateScimToken")
            .WithTags("ScimTokens")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Body.Name!.Trim();
        var value = ScimTokenAuthenticator.Generate();
        var user = request.HttpContext.User;
        var token = new ScimTokenDocument
        {
            Name = name,
            Hash = ScimTokenAuthenticator.Hash(value),
            ExpiresAt = request.Body.ExpiresAt?.ToUniversalTime(),
            CreatedBy = user.FindFirst(JwtClaimTypes.PreferredUserName)?.Value ?? user.FindFirst(JwtClaimTypes.Name)?.Value ?? user.GetSubjectId()
        };
        await request.Db.ScimTokens.InsertOneAsync(token, cancellationToken: cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "SCIM token created", name);

        // There is no endpoint for a single token: the location is where it is revoked.
        return Results.Created($"/api/admin/scim/tokens/{token.Id}", new Response(token, value));
    }
}
