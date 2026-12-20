// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetRegisterPage;

/// <summary>Self-registration, when <c>IdP:Registration:Enabled</c>. The new user signs in at once, or after verifying the e-mail.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Register)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetRegisterPage")
            .WithTags("Registration");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!request.Options.Value.Registration.Enabled)
        {
            return Task.FromResult(Results.NotFound());
        }

        return Task.FromResult(RegisterView.Render(request.Pages, request.HttpContext, request.ReturnUrl, null, null));
    }
}
