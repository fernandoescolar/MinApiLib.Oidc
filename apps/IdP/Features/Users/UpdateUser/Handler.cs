// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateUser;

/// <summary>Changes what the body gives. Everything is checked and saved together, so a 400 means nothing changed.</summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/users/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("UpdateUser")
            .WithTags("Users");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await request.Users.FindByIdAsync(request.Id);
        if (user == null)
        {
            return Results.NotFound();
        }

        var body = request.Body;
        var error = await RolesAndGroups.CheckAsync(request.Db, body.Roles, body.Groups, cancellationToken);
        if (error != null)
        {
            return ApiErrors.Validation(error);
        }

        if (RemovesOwnAdminRole(user, body, request.HttpContext.User))
        {
            return ApiErrors.Validation("You cannot remove your own admin role.", "roles");
        }

        if (body.Enabled == false && user.Id == request.HttpContext.User.GetSubjectId())
        {
            return ApiErrors.Validation("You cannot disable your own account.", "enabled");
        }

        var identityChanged = Apply(body, user);

        // One save: it validates the user (a taken or invalid name) and normalizes the name and the e-mail.
        var result = await request.Users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return ApiErrors.Identity(result);
        }

        if (identityChanged || body.Enabled == false)
        {
            // Sessions end at once.
            await request.Users.UpdateSecurityStampAsync(user);
        }

        if (body.Enabled == false)
        {
            // The applications do not get their tokens back if the user is enabled again.
            await request.Tokens.RevokeAsync(user);
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "User updated", "By an administrator", user.Id, user.UserName);
        return Results.Ok(await Response.FromAsync(user, request.Db, cancellationToken));
    }

    private static bool RemovesOwnAdminRole(IdPUser user, RequestBody body, ClaimsPrincipal caller)
        => body.Roles != null
            && user.Id == caller.GetSubjectId()
            && user.Roles.Contains(ApiAuth.AdminRole, StringComparer.OrdinalIgnoreCase)
            && !body.Roles.Contains(ApiAuth.AdminRole, StringComparer.OrdinalIgnoreCase);

    // Copies the members the body carries. The name and the e-mail identify the user: it returns whether either
    // changed, so that the caller renews the security stamp once the user is saved.
    private static bool Apply(RequestBody body, IdPUser user)
    {
        var identityChanged = false;
        if (!string.IsNullOrWhiteSpace(body.UserName) && body.UserName.Trim() != user.UserName)
        {
            user.UserName = body.UserName.Trim();
            identityChanged = true;
        }

        if (body.Email != null)
        {
            var email = string.IsNullOrWhiteSpace(body.Email) ? null : body.Email.Trim();
            if (!string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
            {
                user.Email = email;
                user.EmailConfirmed = false;
                identityChanged = true;
            }
        }

        if (body.EmailConfirmed is { } confirmed)
        {
            user.EmailConfirmed = confirmed;
        }

        if (body.FirstName != null)
        {
            user.FirstName = body.FirstName.Trim();
        }

        if (body.LastName != null)
        {
            user.LastName = body.LastName.Trim();
        }

        if (body.PhoneNumber != null)
        {
            user.PhoneNumber = string.IsNullOrWhiteSpace(body.PhoneNumber) ? null : body.PhoneNumber.Trim();
        }

        if (body.Enabled is { } enabled && enabled != user.Enabled)
        {
            user.Enabled = enabled;
            user.DisabledByDirectory = false;
        }

        user.Roles = body.Roles ?? user.Roles;
        user.Groups = body.Groups ?? user.Groups;
        user.Claims = body.Claims ?? user.Claims;
        user.Attributes = body.Attributes ?? user.Attributes;

        return identityChanged;
    }
}
