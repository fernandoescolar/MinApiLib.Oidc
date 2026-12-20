// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetLdapServer;

public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/ldap")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .WithName("GetLdapServer")
            .WithTags("LdapAccounts");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = request.Options.Value.Ldap;
        var tls = !string.IsNullOrWhiteSpace(settings.Certificate.Path);
        var accounts = await request.Db.LdapAccounts.ListAsync(all => all.OrderBy(a => a.Name), cancellationToken);
        return Results.Ok(new Response(
            settings.Enabled, settings.BaseDn, settings.Port, tls ? settings.TlsPort : null, tls, settings.AllowPasswordsInClear, settings.AllowUsers,
            accounts.Select(a => LdapAccountModel.From(a, request.Names)).ToList()));
    }
}
