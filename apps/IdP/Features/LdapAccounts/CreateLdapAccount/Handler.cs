// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateLdapAccount;

public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/ldap/accounts")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .WithName("CreateLdapAccount")
            .WithTags("LdapAccounts")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var password = LdapAccountAuthenticator.Generate();
        var user = request.HttpContext.User;
        var account = new LdapAccountDocument
        {
            Name = request.Body.Name!,
            Hash = LdapAccountAuthenticator.Hash(password),
            ExpiresAt = request.Body.ExpiresAt?.ToUniversalTime(),
            CreatedBy = user.FindFirst(JwtClaimTypes.PreferredUserName)?.Value ?? user.FindFirst(JwtClaimTypes.Name)?.Value ?? user.GetSubjectId()
        };
        try
        {
            await request.Db.LdapAccounts.InsertAsync(account, cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            return ApiErrors.Validation("An account with that name already exists.", "name");
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "LDAP account created", account.Name);

        // There is no endpoint for a single account: the location is where it is deleted.
        return Results.Created($"/api/admin/ldap/accounts/{account.Name}", new Response(LdapAccountModel.From(account, request.Names), password));
    }
}
