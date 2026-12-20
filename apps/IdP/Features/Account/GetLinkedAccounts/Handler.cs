// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLinkedAccounts;

/// <summary>The external providers the user can link, and the ones already linked.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/account/external")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<IEnumerable<ResponseItem>>()
            .WithName("GetLinkedAccounts")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        var providers = await request.Providers.GetEnabledAsync(cancellationToken);
        return Results.Ok(providers.Select(p =>
        {
            var login = user.Logins.FirstOrDefault(l => l.LoginProvider == p.Alias);
            return new ResponseItem(p.Alias, p.DisplayName, login != null, login?.ProviderKey, login?.LinkedAt, FlowPages.ExternalChallengeUrl(p.Alias, PageRoutes.AccountLinked, request.Links.CreateToken(user.Id, p.Alias)));
        }));
    }
}
