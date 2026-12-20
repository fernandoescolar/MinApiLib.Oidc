// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostSetupForm;

public sealed record Handler() : PostHandlerAsync<Request>(PageRoutes.Setup)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostSetupForm")
            .WithTags("Setup")
            .RequireRateLimiting(RateLimits.SignIn);

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await request.Setup.IsPendingAsync(cancellationToken))
        {
            return Results.NotFound();
        }

        var username = request.Username?.Trim();
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(request.Password))
        {
            return Again(request, "The setup code, the user name and the password are required.");
        }

        if (request.Password != request.ConfirmPassword)
        {
            return Again(request, "The passwords do not match.");
        }

        var address = request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!request.Attempts.TryBegin(address))
        {
            return Again(request, "Too many attempts. Try again in 15 minutes.");
        }

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        var user = new IdPUser { UserName = username, Email = email, EmailConfirmed = email != null, FirstName = "Administrator" };
        var result = await request.Setup.CreateAsync(request.Code, user, request.Password, request.Users, cancellationToken);
        if (result == null)
        {
            return Again(request, "The setup code is not right, or it has expired.");
        }

        request.Attempts.Forgive(address);
        if (!result.Succeeded)
        {
            return Again(request, string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await request.Events.RaiseAsync(new AuditEvent("Administrator created", user.Id, user.UserName, user.Id, "With a setup code"));
        await SignIn.WithPasswordAsync(request.HttpContext, user, request.Db, request.Events);
        return Results.Redirect(PageRoutes.Admin);
    }

    private static IResult Again(Request request, string error)
        => SetupView.Render(request.Pages, request.HttpContext, error, request.Username, request.Email);
}
