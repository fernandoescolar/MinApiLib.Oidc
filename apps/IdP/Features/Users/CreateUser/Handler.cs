// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateUser;

public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/users")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>(StatusCodes.Status201Created)
            .WithName("CreateUser")
            .WithTags("Users")
            .WithValidation();

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var body = request.Body;
        var error = await RolesAndGroups.CheckAsync(request.Db, body.Roles, body.Groups, cancellationToken);
        if (error != null)
        {
            return ApiErrors.Validation(error);
        }

        var user = new IdPUser
        {
            UserName = body.UserName!.Trim(),
            Email = string.IsNullOrWhiteSpace(body.Email) ? null : body.Email.Trim(),
            EmailConfirmed = body.EmailConfirmed ?? false,
            FirstName = body.FirstName?.Trim(),
            LastName = body.LastName?.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(body.PhoneNumber) ? null : body.PhoneNumber.Trim(),
            Enabled = body.Enabled ?? true,
            Roles = body.Roles ?? [],
            Groups = body.Groups ?? [],
            Claims = body.Claims ?? [],
            Attributes = body.Attributes ?? new Dictionary<string, string>(StringComparer.Ordinal)
        };

        var result = string.IsNullOrEmpty(body.Password) ? await request.Users.CreateAsync(user) : await request.Users.CreateAsync(user, body.Password);
        if (!result.Succeeded)
        {
            return ApiErrors.Identity(result);
        }

        if (body.SendInvitation == true && user.Email != null)
        {
            await request.Emails.SendPasswordResetAsync(request.HttpContext, user, invitation: true);
        }

        await Audit.RaiseAsync(request.Events, request.HttpContext, "User created", "By an administrator", user.Id, user.UserName);
        return Results.CreatedAtRoute("GetUser", new { id = user.Id }, await Response.FromAsync(user, request.Db, cancellationToken));
    }
}
