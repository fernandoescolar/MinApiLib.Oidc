// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddClientSecret;

/// <summary>Adds a secret: a random one, shown once in the answer, or the value given. It is stored hashed, or encrypted when it is a symmetric key.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/clients/{clientId}/secrets")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("AddClientSecret")
            .WithTags("Clients")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = await request.Db.Clients.Find(c => c.ClientId == request.ClientId).FirstOrDefaultAsync(cancellationToken);
        if (client == null)
        {
            return Results.NotFound();
        }

        var body = request.Body;
        var symmetric = body.Type == OidcServerConstants.SecretTypes.SymmetricKey;
        // 64 random bytes are enough for every HMAC algorithm, HS512 included.
        var clear = string.IsNullOrEmpty(body.Value) ? Secrets.Random(symmetric ? 64 : 32) : body.Value;
        var stored = symmetric
            ? Secrets.Symmetric(request.Keys.Protect(clear), body.Description, body.Expiration)
            : Secrets.Hashed(clear, body.Description, body.Expiration);

        client.ClientSecrets.Add(stored);
        await request.Db.UpsertAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client secret added", $"{client.ClientId}: {Secrets.Fingerprint(stored)}", clientId: client.ClientId);
        return Results.Ok(new Response(stored, clear));
    }
}
