// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateIdentityProvider;

/// <summary>Changes what the body gives of an external provider, and registers its authentication scheme again.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/identity-providers/{alias}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UpdateIdentityProvider")
            .WithTags("IdentityProviders");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Alias;
        var provider = await request.Db.IdentityProviders.Find(p => p.Alias == alias).FirstOrDefaultAsync(cancellationToken);
        if (provider == null)
        {
            return Results.NotFound();
        }

        // The body is checked once merged with the stored provider: a member left out is valid when the stored one is.
        var body = request.Body;
        provider.DisplayName = body.DisplayName?.Trim() ?? provider.DisplayName;
        provider.Authority = body.Authority?.Trim().TrimEnd('/') ?? provider.Authority;
        provider.ClientId = body.ClientId?.Trim() ?? provider.ClientId;
        if (string.IsNullOrEmpty(provider.DisplayName) || string.IsNullOrEmpty(provider.ClientId))
        {
            return ApiErrors.Validation("displayName and clientId are required.");
        }

        if (!IdentityProviderDocument.IsValidAuthority(provider.Authority))
        {
            return ApiErrors.Validation(IdentityProviderDocument.AuthorityMessage, "authority");
        }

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

        await request.Db.IdentityProviders.ReplaceOneAsync(p => p.Alias == provider.Alias, provider, cancellationToken: cancellationToken);
        await request.Schemes.SyncAsync(cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Identity provider updated", provider.Alias);
        return Results.Ok(await Response.FromAsync(provider, request.Db, cancellationToken));
    }
}
