// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SignOutEverywhere;

/// <summary>Ends every session of the user, this one included: the cookies stop validating and the refresh tokens and consents go.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/sign-out-everywhere")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .Produces<Response>()
            .WithName("SignOutEverywhere")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        await request.Users.UpdateSecurityStampAsync(user);
        await request.Grants.RemoveAllAsync(new PersistedGrantFilter { SubjectId = user.Id });
        await request.Events.RaiseAsync(new AuditEvent("Signed out everywhere", user.Id, user.UserName, user.Id, "By the user"));

        // The filter of the API would renew this session's cookie with the new stamp: not this time.
        request.HttpContext.SkipIdentitySessionRefresh();
        await request.HttpContext.SignOutAsync();
        return Results.Ok(new Response(PageRoutes.Login));
    }
}
