// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.SetUpTotp;

/// <summary>Starts the setup of an authenticator app: a new key, which is not active until a code of it is checked.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/account/totp/setup")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireUser()
            .RequireRecentSignIn()
            .Produces<Response>()
            .ProducesValidationProblem()
            .WithName("SetUpTotp")
            .WithTags("Account");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await CurrentUser.FindAsync(request.HttpContext, request.Users);
        if (user == null)
        {
            return ApiErrors.Unauthorized();
        }

        if (user.TwoFactorEnabled)
        {
            return ApiErrors.Validation("The authenticator app is already on: turn it off first.");
        }

        await request.Users.ResetAuthenticatorKeyAsync(user);
        var key = await request.Users.GetAuthenticatorKeyAsync(user) ?? throw new InvalidOperationException("No authenticator key.");
        var issuer = request.Options.Value.Name;
        var uri = $"otpauth://totp/{UrlEncoder.Default.Encode(issuer)}:{UrlEncoder.Default.Encode(user.Email ?? user.UserName)}?secret={key}&issuer={UrlEncoder.Default.Encode(issuer)}&digits=6";
        return Results.Ok(new Response(Format(key), uri));
    }

    /// <summary>The key in lower-case groups of four, as authenticator apps show it.</summary>
    private static string Format(string key)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < key.Length; i += 4)
        {
            builder.Append(key.AsSpan(i, Math.Min(4, key.Length - i))).Append(' ');
        }

        return builder.ToString().TrimEnd().ToLowerInvariant();
    }
}
