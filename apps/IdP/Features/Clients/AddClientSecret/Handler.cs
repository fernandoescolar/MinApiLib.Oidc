// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddClientSecret;

/// <summary>Adds a secret: a random one, shown once in the answer, or the value given. It is stored hashed, or
/// encrypted when it is a symmetric key. A public key of the client is stored as it is.</summary>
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

        var client = await request.Db.Clients.FindAsync(request.ClientId, cancellationToken);
        if (client == null)
        {
            return Results.NotFound();
        }

        if (ClientProtocols.IsSaml(client))
        {
            return ApiErrors.Validation("A client of SAML has no secrets: it signs with its certificate.");
        }

        var body = request.Body;
        if (PublicKey.IsType(body.Type))
        {
            var key = Secrets.PublicKey(body.Type!, PublicKey.Read(body.Type!, body.Value).Value!, body.Description, body.Expiration);
            if (client.ClientSecrets.Any(s => s.Type == key.Type && s.Value == key.Value))
            {
                return ApiErrors.Validation("The client already has this key.", "value");
            }

            return await SaveAsync(request, client, key, clear: null, cancellationToken);
        }

        var symmetric = body.Type == OidcServerConstants.SecretTypes.SymmetricKey;
        // 64 random bytes are enough for every HMAC algorithm, HS512 included.
        var clear = string.IsNullOrEmpty(body.Value) ? Secrets.Random(symmetric ? 64 : 32) : body.Value;
        var stored = symmetric
            ? Secrets.Symmetric(request.Keys.Protect(clear), body.Description, body.Expiration)
            : Secrets.Hashed(clear, body.Description, body.Expiration);

        return await SaveAsync(request, client, stored, clear, cancellationToken);
    }

    private static async Task<IResult> SaveAsync(Request request, Client client, Secret stored, string? clear, CancellationToken cancellationToken)
    {
        client.ClientSecrets.Add(stored);
        await request.Db.Clients.SaveAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client secret added", $"{client.ClientId}: {Secrets.Fingerprint(stored)}", clientId: client.ClientId);
        return Results.Ok(new Response(stored, clear));
    }
}
