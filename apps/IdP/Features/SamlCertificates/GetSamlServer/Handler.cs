// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlServer;

/// <summary>What an administrator needs to configure an application of SAML: the addresses of this server and its certificates.</summary>
public sealed record Handler() : GetHandlerAsync<Request>("/api/admin/saml")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<Response>()
            .WithName("GetSamlServer")
            .WithTags("SAML");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var certificates = await request.Certificates.ListAsync(cancellationToken);
        return Results.Ok(new Response(
            await request.Addresses.GetEntityIdAsync(),
            await request.Addresses.GetAsync(PageRoutes.SamlSignIn),
            await request.Addresses.GetAsync(PageRoutes.SamlLogout),
            await request.Addresses.GetAsync(PageRoutes.SamlStart),
            certificates.Select((certificate, i) => SamlCertificateModel.From(certificate, active: i == 0, request.Certificates)).ToList()));
    }
}
