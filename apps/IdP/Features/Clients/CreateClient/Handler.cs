// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateClient;

/// <summary>
/// Creates a client from the full model of the server. Its first secret is generated, and shown once. A client of SAML has no
/// secret: it has its settings in <c>saml</c>.
/// </summary>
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

        if (await request.Db.Clients.FindAsync(client.ClientId, cancellationToken) != null)
        {
            return ApiErrors.Validation("A client with that id already exists.", "clientId");
        }

        if (!ClientProtocols.IsKnown(client.ProtocolType))
        {
            return ApiErrors.Validation("The protocol of a client is oidc, oauth or saml2p.", "protocolType");
        }

        if (ClientProtocols.IsSaml(client))
        {
            return await CreateSamlAsync(request, client, cancellationToken);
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

        await request.Db.Clients.SaveAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client created", client.ClientId, clientId: client.ClientId);
        var node = AdminJson.With(client, client.ClientSecrets);
        node["clientSecret"] = secret;
        return Results.CreatedAtRoute("GetClient", new { clientId = client.ClientId }, node);
    }

    private static async Task<IResult> CreateSamlAsync(Request request, Client body, CancellationToken cancellationToken)
    {
        var client = SamlSettings.ClientOf(body);
        var (application, error, field) = SamlSettings.Read(request.Body, client.ClientId);
        if (application == null)
        {
            return ApiErrors.Validation(error!, field);
        }

        if (await SamlSettings.CheckEntityIdAsync(application, request.Db, cancellationToken) is { } taken)
        {
            return ApiErrors.Validation(taken, "saml.entityId");
        }

        // What is left of a client that could not be created, if anything, goes: the client with that id does not exist.
        await request.Db.SamlApplications.DeleteAsync(a => a.ClientId == client.ClientId, cancellationToken);
        await request.Db.SamlApplications.InsertAsync(application, cancellationToken);
        await request.Db.Clients.SaveAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client created", client.ClientId, clientId: client.ClientId);
        return Results.CreatedAtRoute("GetClient", new { clientId = client.ClientId }, await ClientProtocols.ToJsonAsync(client, request.Db, cancellationToken));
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
