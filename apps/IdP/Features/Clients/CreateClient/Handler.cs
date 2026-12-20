// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateClient;

/// <summary>Creates a client from the full model of the server. Its first secret is generated, and shown once.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/clients")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status201Created, contentType: "application/json")
            .ProducesValidationProblem()
            .WithName("CreateClient")
            .WithTags("Clients");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (client, error) = Parse(request.Body);
        if (client == null)
        {
            return ApiErrors.Validation(error ?? "Invalid client.");
        }

        if (await request.Db.Clients.Find(c => c.ClientId == client.ClientId).AnyAsync(cancellationToken))
        {
            return ApiErrors.Validation("A client with that id already exists.", "clientId");
        }

        // The initial secret is stored hashed; the caller keeps the clear value.
        string? secret = null;
        if (client.RequireClientSecret && !client.AllowedGrantTypes.All(g => g == GrantType.Implicit))
        {
            var (clear, stored) = Secrets.Generate("Initial secret", null);
            client.ClientSecrets.Add(stored);
            secret = clear;
        }

        var validation = await ValidateAsync(request.Validator, client);
        if (validation != null)
        {
            return ApiErrors.Validation(validation);
        }

        await request.Db.UpsertAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client created", client.ClientId, clientId: client.ClientId);
        var node = AdminJson.With(client, client.ClientSecrets);
        node["clientSecret"] = secret;
        return Results.CreatedAtRoute("GetClient", new { clientId = client.ClientId }, node);
    }

    private static (Client? Client, string? Error) Parse(JsonElement body)
    {
        try
        {
            var client = AdminJson.Read<Client>(body);
            if (client == null)
            {
                return (null, "The body is not a client.");
            }

            if (string.IsNullOrWhiteSpace(client.ClientId))
            {
                return (null, "clientId is required.");
            }

            return (client, null);
        }
        catch (InvalidOperationException ex)
        {
            // Client.AllowedGrantTypes rejects invalid combinations.
            return (null, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return (null, ex.Message);
        }
    }

    private static async Task<string?> ValidateAsync(IClientConfigurationValidator validator, Client client)
    {
        var context = new ClientConfigurationValidationContext(client);
        await validator.ValidateAsync(context);
        return context.IsValid ? null : context.ErrorMessage ?? "The client configuration is not valid.";
    }
}
