// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateIdentityProvider;

/// <summary>Adds an external OpenID Connect provider, and registers its authentication scheme at once.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/identity-providers")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>(StatusCodes.Status201Created)
            .WithName("CreateIdentityProvider")
            .WithTags("IdentityProviders")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var body = request.Body;
        var provider = new IdentityProviderDocument
        {
            Alias = body.Alias!,
            DisplayName = body.DisplayName!.Trim(),
            Authority = body.Authority!.Trim().TrimEnd('/'),
            ClientId = body.ClientId!.Trim()
        };

        if (!string.IsNullOrEmpty(body.ClientSecret))
        {
            provider.ClientSecret = request.Schemes.ProtectSecret(body.ClientSecret);
        }

        provider.Enabled = body.Enabled ?? provider.Enabled;
        provider.Scopes = body.Scopes?.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct().ToList() ?? provider.Scopes;
        if (!provider.Scopes.Contains("openid"))
        {
            provider.Scopes.Insert(0, "openid");
        }

        provider.GetClaimsFromUserInfoEndpoint = body.GetClaimsFromUserInfoEndpoint ?? provider.GetClaimsFromUserInfoEndpoint;
        provider.UsePkce = body.UsePkce ?? provider.UsePkce;
        provider.AutoProvision = body.AutoProvision ?? provider.AutoProvision;
        provider.TrustEmail = body.TrustEmail ?? provider.TrustEmail;
        provider.ShowOnLoginPage = body.ShowOnLoginPage ?? provider.ShowOnLoginPage;
        provider.Order = body.Order ?? provider.Order;
        provider.UpdatedAt = DateTime.UtcNow;

        try
        {
            await request.Db.IdentityProviders.InsertOneAsync(provider, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return ApiErrors.Validation("A provider with that alias already exists.", "alias");
        }

        await request.Schemes.SyncAsync(cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Identity provider created", provider.Alias);
        return Results.CreatedAtRoute("GetIdentityProvider", new { alias = provider.Alias }, await Response.FromAsync(provider, request.Db, cancellationToken));
    }
}
