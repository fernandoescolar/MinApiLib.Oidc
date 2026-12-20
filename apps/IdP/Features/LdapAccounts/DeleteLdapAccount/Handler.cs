// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteLdapAccount;

public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/ldap/accounts/{name}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteLdapAccount")
            .WithTags("LdapAccounts");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = request.Name;
        if (await request.Db.LdapAccounts.DeleteAsync(a => a.Name == name, cancellationToken) == 0)
        {
            return Results.NotFound();
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "LDAP account deleted", name);
        return Results.NoContent();
    }
}
