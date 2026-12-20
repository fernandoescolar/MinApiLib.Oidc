// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateClient;

/// <summary>Replaces a client with the model given. Its id and its secrets are kept.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/clients/{clientId}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UpdateClient")
            .WithTags("Clients");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var existing = await request.Db.Clients.Find(c => c.ClientId == request.ClientId).FirstOrDefaultAsync(cancellationToken);
        if (existing == null)
        {
            return Results.NotFound();
        }

        var (client, error) = Parse(request.Body);
        if (client == null)
        {
            return ApiErrors.Validation(error ?? "Invalid client.");
        }

        client.ClientId = existing.ClientId;
        client.ClientSecrets = existing.ClientSecrets;

        var validation = await ValidateAsync(request.Validator, client);
        if (validation != null)
        {
            return ApiErrors.Validation(validation);
        }

        await request.Db.UpsertAsync(client, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Client updated", client.ClientId, clientId: client.ClientId);
        return Results.Json(AdminJson.With(client, client.ClientSecrets), AdminJson.Options);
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
