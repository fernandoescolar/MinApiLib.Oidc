// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.TestDirectory;

/// <summary>Connects to the directory as it is stored and, with a name, shows the account its user would have.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/directories/{alias}/actions/test")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("TestDirectory")
            .WithTags("Directories");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var alias = request.Alias;
        var directory = await request.Db.Directories.FindAsync(d => d.Alias == alias, cancellationToken);
        if (directory == null)
        {
            return Results.NotFound();
        }

        try
        {
            await using var client = await request.Connector.ConnectAsync(directory, cancellationToken);
            var userName = request.Body.UserName?.Trim();
            if (string.IsNullOrEmpty(userName))
            {
                // Any user shows that the base, the filter and the permissions are right.
                await foreach (var _ in DirectoryConnector.ListAsync(client, directory, cancellationToken))
                {
                    return Results.Ok(new Response(null, null));
                }

                return Results.Ok(new Response("It connected, but the search found no users.", null));
            }

            var entry = await DirectoryConnector.FindByNameAsync(client, directory, userName, cancellationToken);
            if (entry == null)
            {
                return Results.Ok(new Response("It connected, but there is no user with that name, or there is more than one.", null));
            }

            var user = new IdPUser { UserName = string.Empty };
            DirectoryUserMapping.Apply(directory, entry, await DirectoryConnector.GroupsOfAsync(client, directory, entry, cancellationToken), user);
            var groups = await request.Db.GroupsOfAsync(user, cancellationToken);
            var id = DirectoryConnector.IdOf(directory, entry);
            return Results.Ok(new Response(
                id == null ? $"The user has no {directory.IdAttribute}, so it could not sign in." : null,
                new ResponseUser(entry.Dn, id, user.UserName, user.Email, user.FirstName, user.LastName, user.PhoneNumber, user.Attributes, groups.Select(g => g.Name).ToList())));
        }
        catch (LdapException ex)
        {
            return Results.Ok(new Response(ex.Message, null));
        }
    }
}
