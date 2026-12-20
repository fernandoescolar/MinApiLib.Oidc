// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SetUserPassword;

/// <summary>Sets the password of a user, whether it had one or not. Its sessions and the tokens of the applications end.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/users/{id}/password")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("SetUserPassword")
            .WithTags("Users")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        if (user.Directory is { } alias)
        {
            if (await request.Db.Directories.AnyAsync(d => d.Alias == alias, cancellationToken))
            {
                return ApiErrors.Validation("The password of this user is in its directory.");
            }

            // The directory was deleted: with a password of its own, the user is one of this server.
            user.Directory = null;
            user.DirectoryId = null;
        }

        // A reset checks the password policy before it changes anything, and saves once: a password that is
        // rejected leaves the current one in place. It renews the security stamp too.
        var token = await request.Users.GeneratePasswordResetTokenAsync(user);
        var result = await request.Users.ResetPasswordAsync(user, token, request.Body.Password!);
        if (!result.Succeeded)
        {
            return ApiErrors.Identity(result);
        }

        await request.Tokens.RevokeAsync(user);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "Password set", "By an administrator", user.Id, user.UserName);
        return Results.NoContent();
    }
}
